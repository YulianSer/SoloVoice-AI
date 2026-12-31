using System.Buffers.Binary;
using System.Formats.Tar;
using System.IO.Compression;
using System.Net.Http;
using System.Security.Cryptography;
using System.Text;
using DiscUtils;
using DiscUtils.SquashFs;
using SoloVoice.Services;

namespace SoloVoice.LinuxPackager;

internal static class Program
{
    private static readonly UTF8Encoding Utf8NoBom = new(encoderShouldEmitUTF8Identifier: false);
    private static readonly DateTime FixedBuildUtc = new(2026, 12, 27, 18, 0, 0, DateTimeKind.Utc);
    private static readonly int FixedUnixMtime = (int)new DateTimeOffset(FixedBuildUtc).ToUnixTimeSeconds();

    private sealed record PackagedItem(
        string UnixPath,       // e.g. "/opt/solovoice-ai/SoloVoice"
        bool IsDirectory,
        bool IsExecutable,
        byte[]? Content,
        string? LocalSourcePath,
        long Length,
        bool OwnedByPackageInRpm);

    public static int Main(string[] args)
    {
        string version = "1.0.19";
        string publishDir = "";
        string packagingDir = "";
        string outputDir = "";

        for (int i = 0; i < args.Length - 1; i++)
        {
            switch (args[i])
            {
                case "--version": version = args[++i]; break;
                case "--publish-dir": publishDir = args[++i]; break;
                case "--packaging-dir": packagingDir = args[++i]; break;
                case "--output-dir": outputDir = args[++i]; break;
            }
        }

        if (string.IsNullOrWhiteSpace(publishDir) || !Directory.Exists(publishDir))
        {
            Console.Error.WriteLine($"ERROR: --publish-dir does not exist: '{publishDir}'");
            return 1;
        }
        if (string.IsNullOrWhiteSpace(packagingDir) || !Directory.Exists(packagingDir))
        {
            Console.Error.WriteLine($"ERROR: --packaging-dir does not exist: '{packagingDir}'");
            return 1;
        }
        if (string.IsNullOrWhiteSpace(outputDir))
        {
            Console.Error.WriteLine("ERROR: --output-dir is required.");
            return 1;
        }

        Directory.CreateDirectory(outputDir);

        Console.WriteLine($"[Packager] Preparing SoloVoice AI v{version} Linux packages...");

        // 1. Extract official SoloVoice.ico PNG frames (256 & 64) so Linux and Windows share the identical app icon
        byte[] icon64 = LinuxIconGenerator.RenderIconPngBytes(64, active: true);
        byte[] icon128 = LinuxIconGenerator.RenderIconPngBytes(128, active: true);
        byte[] icon256 = LinuxIconGenerator.RenderIconPngBytes(256, active: true);

        string repoIcoPath = Path.GetFullPath(Path.Combine(packagingDir, "..", "..", "SoloVoice.ico"));
        if (File.Exists(repoIcoPath))
        {
            byte[] icoRaw = File.ReadAllBytes(repoIcoPath);
            if (LinuxIconGenerator.TryExtractPngFromIcoBytes(icoRaw, 64, out byte[]? ico64) && ico64 != null)
                icon64 = ico64;
            if (LinuxIconGenerator.TryExtractPngFromIcoBytes(icoRaw, 256, out byte[]? ico256) && ico256 != null)
            {
                icon256 = ico256;
                icon128 = ico256;
            }
        }

        // 2. Load & normalize packaging scripts and metadata to strict LF without BOM
        byte[] launcherBytes = ReadLfBytes(Path.Combine(packagingDir, "solovoice-ai-launcher.sh"));
        string desktopText = ReadLfString(Path.Combine(packagingDir, "solovoice-ai.desktop"));
        byte[] desktopSystemBytes = Utf8NoBom.GetBytes(desktopText);
        byte[] metainfoBytes = ReadLfBytes(Path.Combine(packagingDir, "io.github.yulianser.solovoice.metainfo.xml"));
        byte[] copyrightBytes = Utf8NoBom.GetBytes(BuildDebianCopyright(version));

        // 3. Collect all published Linux runtime files (excluding Windows native PE strays / PDBs)
        var runtimeFiles = new List<(string RelUnix, string FullPath, long Size, bool IsExec)>();
        foreach (string file in Directory.EnumerateFiles(publishDir, "*", SearchOption.AllDirectories))
        {
            string fileName = Path.GetFileName(file);
            if (fileName.Equals("onnxruntime.dll", StringComparison.OrdinalIgnoreCase) ||
                fileName.Equals("onnxruntime_providers_shared.dll", StringComparison.OrdinalIgnoreCase) ||
                fileName.EndsWith(".pdb", StringComparison.OrdinalIgnoreCase))
            {
                continue;
            }

            string rel = Path.GetRelativePath(publishDir, file).Replace('\\', '/');
            long len = new FileInfo(file).Length;
            bool isExec = rel.Equals("SoloVoice", StringComparison.Ordinal) ||
                          fileName.EndsWith(".so", StringComparison.Ordinal) ||
                          fileName.Contains(".so.", StringComparison.Ordinal);

            runtimeFiles.Add((rel, file, len, isExec));
        }
        runtimeFiles.Sort((a, b) => string.CompareOrdinal(a.RelUnix, b.RelUnix));

        Console.WriteLine($"[Packager] Collected {runtimeFiles.Count} Linux runtime files.");

        // Build canonical item manifest for .deb & .rpm
        var items = BuildSystemItemList(
            runtimeFiles, launcherBytes, desktopSystemBytes, metainfoBytes, copyrightBytes,
            icon64, icon128, icon256);

        string debPath = Path.Combine(outputDir, $"SoloVoice_AI_v{version}_amd64.deb");
        string rpmPath = Path.Combine(outputDir, $"SoloVoice_AI_v{version}_x86_64.rpm");
        string appImagePath = Path.Combine(outputDir, $"SoloVoice_AI_v{version}_x86_64.AppImage");

        BuildDebPackage(debPath, version, items);
        VerifyDebPackage(debPath);

        BuildRpmPackage(rpmPath, version, items);
        VerifyRpmPackage(rpmPath);

        BuildAppImagePackage(
            appImagePath, packagingDir, runtimeFiles, launcherBytes, desktopText, metainfoBytes,
            icon64, icon128, icon256);
        VerifyAppImagePackage(appImagePath, packagingDir);

        Console.WriteLine("[Packager] All 3 Linux installers built and verified successfully!");
        return 0;
    }

    private static List<PackagedItem> BuildSystemItemList(
        List<(string RelUnix, string FullPath, long Size, bool IsExec)> runtimeFiles,
        byte[] launcherBytes,
        byte[] desktopBytes,
        byte[] metainfoBytes,
        byte[] copyrightBytes,
        byte[] icon64,
        byte[] icon128,
        byte[] icon256)
    {
        var map = new Dictionary<string, PackagedItem>(StringComparer.Ordinal);

        void AddDir(string path, bool ownedInRpm)
        {
            if (!map.ContainsKey(path))
                map[path] = new PackagedItem(path, true, true, null, null, 0, ownedInRpm);
        }

        void AddMemFile(string path, byte[] data, bool exec)
        {
            map[path] = new PackagedItem(path, false, exec, data, null, data.Length, true);
        }

        // System parent dirs (needed in .deb data.tar.gz, NOT owned in .rpm)
        string[] sysDirs =
        [
            "/opt",
            "/usr",
            "/usr/bin",
            "/usr/share",
            "/usr/share/applications",
            "/usr/share/metainfo",
            "/usr/share/doc",
            "/usr/share/pixmaps",
            "/usr/share/icons",
            "/usr/share/icons/hicolor",
            "/usr/share/icons/hicolor/64x64",
            "/usr/share/icons/hicolor/64x64/apps",
            "/usr/share/icons/hicolor/128x128",
            "/usr/share/icons/hicolor/128x128/apps",
            "/usr/share/icons/hicolor/256x256",
            "/usr/share/icons/hicolor/256x256/apps"
        ];
        foreach (string d in sysDirs)
            AddDir(d, ownedInRpm: false);

        // Package-owned directories
        AddDir("/opt/solovoice-ai", ownedInRpm: true);
        AddDir("/usr/share/doc/solovoice-ai", ownedInRpm: true);

        foreach (var rf in runtimeFiles)
        {
            string fullUnix = "/opt/solovoice-ai/" + rf.RelUnix;
            int slash = fullUnix.LastIndexOf('/');
            if (slash > "/opt/solovoice-ai".Length)
            {
                string subDir = fullUnix[..slash];
                // Ensure intermediate subdirectories under /opt/solovoice-ai exist
                string[] parts = subDir.Split('/', StringSplitOptions.RemoveEmptyEntries);
                string cur = "";
                for (int i = 0; i < parts.Length; i++)
                {
                    cur += "/" + parts[i];
                    if (cur.StartsWith("/opt/solovoice-ai/", StringComparison.Ordinal))
                        AddDir(cur, ownedInRpm: true);
                }
            }

            map[fullUnix] = new PackagedItem(fullUnix, false, rf.IsExec, null, rf.FullPath, rf.Size, true);
        }

        AddMemFile("/usr/bin/solovoice-ai", launcherBytes, exec: true);
        AddMemFile("/usr/share/applications/solovoice-ai.desktop", desktopBytes, exec: false);
        AddMemFile("/usr/share/metainfo/io.github.yulianser.solovoice.metainfo.xml", metainfoBytes, exec: false);
        AddMemFile("/usr/share/doc/solovoice-ai/copyright", copyrightBytes, exec: false);
        AddMemFile("/usr/share/pixmaps/solovoice-ai.png", icon256, exec: false);
        AddMemFile("/usr/share/icons/hicolor/64x64/apps/solovoice-ai.png", icon64, exec: false);
        AddMemFile("/usr/share/icons/hicolor/128x128/apps/solovoice-ai.png", icon128, exec: false);
        AddMemFile("/usr/share/icons/hicolor/256x256/apps/solovoice-ai.png", icon256, exec: false);

        return map.Values.OrderBy(x => x.UnixPath, StringComparer.Ordinal).ToList();
    }

    // =========================================================================
    // 1. DEBIAN / UBUNTU (.deb) BUILDER & VERIFIER
    // =========================================================================
    private static void BuildDebPackage(string debPath, string version, List<PackagedItem> items)
    {
        Console.WriteLine($"[DEB] Building {debPath} ...");

        long installedBytes = items.Where(i => !i.IsDirectory).Sum(i => i.Length);
        long installedKb = Math.Max(1, (installedBytes + 1023) / 1024);

        // Compute md5sums & data.tar.gz simultaneously
        var md5Sb = new StringBuilder();
        byte[] dataTarGz;
        using (var dataMs = new MemoryStream())
        {
            using (var gz = new GZipStream(dataMs, CompressionLevel.Optimal, leaveOpen: true))
            using (var tar = new TarWriter(gz, TarEntryFormat.Gnu, leaveOpen: false))
            {
                WriteGnuTarDirectory(tar, "./");
                foreach (var item in items)
                {
                    string tarName = "." + item.UnixPath;
                    if (item.IsDirectory)
                    {
                        WriteGnuTarDirectory(tar, tarName + "/");
                    }
                    else
                    {
                        byte[] bytes = GetItemBytes(item);
                        byte[] md5 = MD5.HashData(bytes);
                        md5Sb.Append(Convert.ToHexStringLower(md5))
                             .Append("  ")
                             .Append(item.UnixPath.TrimStart('/'))
                             .Append('\n');

                        WriteGnuTarFile(tar, tarName, bytes, item.IsExecutable);
                    }
                }
            }
            dataTarGz = dataMs.ToArray();
        }

        string controlText =
            $"Package: solovoice-ai\n" +
            $"Version: {version}\n" +
            $"Section: sound\n" +
            $"Priority: optional\n" +
            $"Architecture: amd64\n" +
            $"Installed-Size: {installedKb}\n" +
            $"Depends: libc6 (>= 2.31), libstdc++6, libgcc-s1 | libgcc1, zlib1g, libx11-6, libxext6, libxi6, libxrandr2, libxcursor1, libxrender1, libice6, libsm6, libfontconfig1, libfreetype6, libpulse0, pulseaudio-utils\n" +
            $"Recommends: libssl3t64 | libssl3 | libssl1.1, libicu85 | libicu84 | libicu83 | libicu82 | libicu81 | libicu80 | libicu79 | libicu78 | libicu77 | libicu76 | libicu75 | libicu74 | libicu73 | libicu72 | libicu71 | libicu70 | libicu69 | libicu68 | libicu67 | libicu66\n" +
            $"Suggests: pipewire-pulse | pulseaudio, pkexec | policykit-1, zenity | kdialog\n" +
            $"Maintainer: YulianSer <https://github.com/YulianSer/SoloVoice-AI>\n" +
            $"Homepage: https://github.com/YulianSer/SoloVoice-AI\n" +
            $"Description: Real-time neural target-speaker voice isolation and virtual microphone\n" +
            $" SoloVoice AI isolates your registered voice in real time at 48 kHz using a\n" +
            $" 12-second voiceprint enrollment (WeSpeaker ResNet34 + VoxLock TSE-BSRNN +\n" +
            $" RNNoise), suppressing background chatter, TV/speakers, and room noise.\n" +
            $" Creates a native PipeWire / PulseAudio virtual microphone compatible with\n" +
            $" Discord, Telegram, WebRTC browsers, OBS Studio, and Steam games.\n";

        string postinstText =
            "#!/bin/sh\n" +
            "set -e\n" +
            "chmod 0755 /opt/solovoice-ai/SoloVoice /usr/bin/solovoice-ai 2>/dev/null || true\n" +
            "if command -v update-desktop-database >/dev/null 2>&1; then\n" +
            "    update-desktop-database -q /usr/share/applications 2>/dev/null || true\n" +
            "fi\n" +
            "if command -v gtk-update-icon-cache >/dev/null 2>&1; then\n" +
            "    gtk-update-icon-cache -q -t -f /usr/share/icons/hicolor 2>/dev/null || true\n" +
            "fi\n" +
            "exit 0\n";

        string prermText =
            "#!/bin/sh\n" +
            "set -e\n" +
            "if [ \"$1\" = \"remove\" ] || [ \"$1\" = \"purge\" ]; then\n" +
            "    # Restore physical default microphone and unload virtual mic modules for active desktop users\n" +
            "    for rdir in /run/user/*; do\n" +
            "        [ -d \"$rdir\" ] || continue\n" +
            "        uid=\"$(basename \"$rdir\")\"\n" +
            "        uname=\"$(id -nu \"$uid\" 2>/dev/null || true)\"\n" +
            "        if [ -n \"$uname\" ] && [ -S \"$rdir/pulse/native\" ]; then\n" +
            "            su - \"$uname\" -c \"XDG_RUNTIME_DIR=$rdir /opt/solovoice-ai/SoloVoice --restore-mic\" >/dev/null 2>&1 || true\n" +
            "        fi\n" +
            "    done\n" +
            "    pkill -f '/opt/solovoice-ai/SoloVoice' >/dev/null 2>&1 || true\n" +
            "fi\n" +
            "exit 0\n";

        string postrmText =
            "#!/bin/sh\n" +
            "set -e\n" +
            "if command -v update-desktop-database >/dev/null 2>&1; then\n" +
            "    update-desktop-database -q /usr/share/applications 2>/dev/null || true\n" +
            "fi\n" +
            "if command -v gtk-update-icon-cache >/dev/null 2>&1; then\n" +
            "    gtk-update-icon-cache -q -t -f /usr/share/icons/hicolor 2>/dev/null || true\n" +
            "fi\n" +
            "exit 0\n";

        byte[] controlTarGz;
        using (var ctrlMs = new MemoryStream())
        {
            using (var gz = new GZipStream(ctrlMs, CompressionLevel.Optimal, leaveOpen: true))
            using (var tar = new TarWriter(gz, TarEntryFormat.Gnu, leaveOpen: false))
            {
                WriteGnuTarDirectory(tar, "./");
                WriteGnuTarFile(tar, "./control", Utf8NoBom.GetBytes(controlText), isExec: false);
                WriteGnuTarFile(tar, "./md5sums", Utf8NoBom.GetBytes(md5Sb.ToString()), isExec: false);
                WriteGnuTarFile(tar, "./postinst", Utf8NoBom.GetBytes(postinstText), isExec: true);
                WriteGnuTarFile(tar, "./prerm", Utf8NoBom.GetBytes(prermText), isExec: true);
                WriteGnuTarFile(tar, "./postrm", Utf8NoBom.GetBytes(postrmText), isExec: true);
            }
            controlTarGz = ctrlMs.ToArray();
        }

        using var outFs = new FileStream(debPath, FileMode.Create, FileAccess.Write, FileShare.None);
        outFs.Write(Encoding.ASCII.GetBytes("!<arch>\n"));
        WriteArMember(outFs, "debian-binary", Encoding.ASCII.GetBytes("2.0\n"));
        WriteArMember(outFs, "control.tar.gz", controlTarGz);
        WriteArMember(outFs, "data.tar.gz", dataTarGz);
    }

    private static void WriteArMember(Stream outStream, string name, byte[] payload)
    {
        string header =
            name.PadRight(16, ' ') +
            FixedUnixMtime.ToString().PadRight(12, ' ') +
            "0".PadRight(6, ' ') +
            "0".PadRight(6, ' ') +
            "100644".PadRight(8, ' ') +
            payload.Length.ToString().PadRight(10, ' ') +
            "`\n";

        byte[] hdrBytes = Encoding.ASCII.GetBytes(header);
        if (hdrBytes.Length != 60)
            throw new InvalidOperationException($"Invalid ar header size: {hdrBytes.Length}");

        outStream.Write(hdrBytes);
        outStream.Write(payload);
        if ((payload.Length & 1) != 0)
            outStream.WriteByte((byte)'\n');
    }

    private static void WriteGnuTarDirectory(TarWriter tar, string name)
    {
        var entry = new GnuTarEntry(TarEntryType.Directory, name)
        {
            Uid = 0,
            Gid = 0,
            UserName = "root",
            GroupName = "root",
            ModificationTime = FixedBuildUtc,
            Mode = UnixFileMode.UserRead | UnixFileMode.UserWrite | UnixFileMode.UserExecute |
                   UnixFileMode.GroupRead | UnixFileMode.GroupExecute |
                   UnixFileMode.OtherRead | UnixFileMode.OtherExecute
        };
        tar.WriteEntry(entry);
    }

    private static void WriteGnuTarFile(TarWriter tar, string name, byte[] content, bool isExec)
    {
        var mode = UnixFileMode.UserRead | UnixFileMode.UserWrite |
                   UnixFileMode.GroupRead | UnixFileMode.OtherRead;
        if (isExec)
            mode |= UnixFileMode.UserExecute | UnixFileMode.GroupExecute | UnixFileMode.OtherExecute;

        var entry = new GnuTarEntry(TarEntryType.RegularFile, name)
        {
            Uid = 0,
            Gid = 0,
            UserName = "root",
            GroupName = "root",
            ModificationTime = FixedBuildUtc,
            Mode = mode,
            DataStream = new MemoryStream(content, writable: false)
        };
        tar.WriteEntry(entry);
    }

    private static void VerifyDebPackage(string debPath)
    {
        using var fs = File.OpenRead(debPath);
        byte[] magic = new byte[8];
        fs.ReadExactly(magic);
        if (Encoding.ASCII.GetString(magic) != "!<arch>\n")
            throw new InvalidDataException("DEB verification failed: invalid ar magic.");

        bool sawDebianBinary = false, sawControl = false, sawData = false;
        byte[] hdr = new byte[60];
        while (fs.Position < fs.Length)
        {
            fs.ReadExactly(hdr);
            string memberName = Encoding.ASCII.GetString(hdr, 0, 16).Trim();
            long size = long.Parse(Encoding.ASCII.GetString(hdr, 48, 10).Trim());
            byte[] data = new byte[size];
            fs.ReadExactly(data);
            if ((size & 1) != 0 && fs.Position < fs.Length)
                fs.ReadByte();

            if (memberName == "debian-binary")
            {
                if (Encoding.ASCII.GetString(data) != "2.0\n")
                    throw new InvalidDataException("DEB verification failed: invalid debian-binary.");
                sawDebianBinary = true;
            }
            else if (memberName == "control.tar.gz")
            {
                using var gz = new GZipStream(new MemoryStream(data), CompressionMode.Decompress);
                using var tr = new TarReader(gz);
                var names = new HashSet<string>(StringComparer.Ordinal);
                while (tr.GetNextEntry() is { } e)
                    names.Add(e.Name);
                if (!names.Contains("./control") || !names.Contains("./postinst") || !names.Contains("./prerm"))
                    throw new InvalidDataException("DEB verification failed: missing control scripts.");
                sawControl = true;
            }
            else if (memberName == "data.tar.gz")
            {
                using var gz = new GZipStream(new MemoryStream(data), CompressionMode.Decompress);
                using var tr = new TarReader(gz);
                bool foundBin = false, foundDesktop = false, foundRnnoise = false;
                while (tr.GetNextEntry() is { } e)
                {
                    if (e.Name == "./opt/solovoice-ai/SoloVoice")
                    {
                        foundBin = true;
                        if ((e.Mode & UnixFileMode.UserExecute) == 0)
                            throw new InvalidDataException("DEB verification failed: SoloVoice not executable.");
                    }
                    else if (e.Name == "./usr/share/applications/solovoice-ai.desktop")
                        foundDesktop = true;
                    else if (e.Name == "./opt/solovoice-ai/librnnoise.so")
                        foundRnnoise = true;
                    else if (e.Name.EndsWith("/onnxruntime.dll", StringComparison.OrdinalIgnoreCase))
                        throw new InvalidDataException("DEB verification failed: Windows onnxruntime.dll leaked.");
                }
                if (!foundBin || !foundDesktop || !foundRnnoise)
                    throw new InvalidDataException("DEB verification failed: missing core payload files.");
                sawData = true;
            }
        }

        if (!sawDebianBinary || !sawControl || !sawData)
            throw new InvalidDataException("DEB verification failed: incomplete ar archive.");

        Console.WriteLine($"[DEB] Verified OK ({new FileInfo(debPath).Length / (1024.0 * 1024.0):F2} MB)");
    }

    // =========================================================================
    // 2. FEDORA / RHEL / OPENSUSE (.rpm) v4 BUILDER & VERIFIER
    // =========================================================================
    private sealed record RpmTagEntry(int Tag, int Type, int Count, byte[] Data, int Alignment);

    private static void BuildRpmPackage(string rpmPath, string version, List<PackagedItem> allItems)
    {
        Console.WriteLine($"[RPM] Building {rpmPath} ...");

        var rpmItems = allItems
            .Where(i => !i.IsDirectory || i.OwnedByPackageInRpm)
            .OrderBy(i => i.UnixPath, StringComparer.Ordinal)
            .ToList();

        // 1. Build SVR4 070701 New ASCII cpio payload & collect per-file metadata
        byte[] uncompressedCpio;
        int fileCount = rpmItems.Count;
        var fileSizes = new int[fileCount];
        var fileModes = new short[fileCount];
        var fileRdevs = new short[fileCount];
        var fileMtimes = new int[fileCount];
        var fileDigests = new string[fileCount];
        var fileLinkTos = new string[fileCount];
        var fileFlags = new int[fileCount];
        var fileUsers = new string[fileCount];
        var fileGroups = new string[fileCount];
        var fileDevices = new int[fileCount];
        var fileInodes = new int[fileCount];
        var fileLangs = new string[fileCount];
        var dirNamesList = new List<string>();
        var dirIndexMap = new Dictionary<string, int>(StringComparer.Ordinal);
        var dirIndexes = new int[fileCount];
        var baseNames = new string[fileCount];
        long totalInstalledSize = 0;

        using (var cpioMs = new MemoryStream())
        {
            for (int i = 0; i < fileCount; i++)
            {
                var item = rpmItems[i];
                byte[] content = item.IsDirectory ? [] : GetItemBytes(item);
                int mode = item.IsDirectory
                    ? 0x41ED // 0040755 (S_IFDIR | 0755)
                    : (item.IsExecutable ? 0x81ED : 0x81A4); // 0100755 or 0100644

                int inode = i + 1;
                int nlink = item.IsDirectory ? 2 : 1;
                WriteCpioEntry(cpioMs, "." + item.UnixPath, inode, mode, nlink, FixedUnixMtime, content);

                fileSizes[i] = content.Length;
                totalInstalledSize += content.Length;
                fileModes[i] = unchecked((short)mode);
                fileRdevs[i] = 0;
                fileMtimes[i] = FixedUnixMtime;
                fileDigests[i] = item.IsDirectory ? "" : Convert.ToHexStringLower(SHA256.HashData(content));
                fileLinkTos[i] = "";
                fileFlags[i] = item.UnixPath.StartsWith("/usr/share/doc/", StringComparison.Ordinal) ? 2 : 0;
                fileUsers[i] = "root";
                fileGroups[i] = "root";
                fileDevices[i] = 1;
                fileInodes[i] = inode;
                fileLangs[i] = "";

                int lastSlash = item.UnixPath.LastIndexOf('/');
                string dirName = item.UnixPath[..(lastSlash + 1)];
                string baseName = item.UnixPath[(lastSlash + 1)..];
                if (!dirIndexMap.TryGetValue(dirName, out int dIdx))
                {
                    dIdx = dirNamesList.Count;
                    dirNamesList.Add(dirName);
                    dirIndexMap[dirName] = dIdx;
                }
                dirIndexes[i] = dIdx;
                baseNames[i] = baseName;
            }

            WriteCpioEntry(cpioMs, "TRAILER!!!", inode: 0, mode: 0, nlink: 1, mtime: 0, content: []);
            uncompressedCpio = cpioMs.ToArray();
        }

        byte[] compressedCpio;
        using (var gzMs = new MemoryStream())
        {
            using (var gz = new GZipStream(gzMs, CompressionLevel.Optimal, leaveOpen: true))
            {
                gz.Write(uncompressedCpio);
            }
            compressedCpio = gzMs.ToArray();
        }

        // 2. Build Main Metadata Header (Immutable v4 Header with Region Tag 63)
        string postInScript =
            "chmod 0755 /opt/solovoice-ai/SoloVoice /usr/bin/solovoice-ai 2>/dev/null || true\n" +
            "if command -v update-desktop-database >/dev/null 2>&1; then update-desktop-database -q /usr/share/applications 2>/dev/null || true; fi\n" +
            "if command -v gtk-update-icon-cache >/dev/null 2>&1; then gtk-update-icon-cache -q -t -f /usr/share/icons/hicolor 2>/dev/null || true; fi\n" +
            "exit 0\n";

        string preUnScript =
            "if [ \"$1\" = \"0\" ]; then\n" +
            "    for rdir in /run/user/*; do\n" +
            "        [ -d \"$rdir\" ] || continue\n" +
            "        uid=\"$(basename \"$rdir\")\"\n" +
            "        uname=\"$(id -nu \"$uid\" 2>/dev/null || true)\"\n" +
            "        if [ -n \"$uname\" ] && [ -S \"$rdir/pulse/native\" ]; then\n" +
            "            su - \"$uname\" -c \"XDG_RUNTIME_DIR=$rdir /opt/solovoice-ai/SoloVoice --restore-mic\" >/dev/null 2>&1 || true\n" +
            "        fi\n" +
            "    done\n" +
            "    pkill -f '/opt/solovoice-ai/SoloVoice' >/dev/null 2>&1 || true\n" +
            "fi\n" +
            "exit 0\n";

        string postUnScript =
            "if command -v update-desktop-database >/dev/null 2>&1; then update-desktop-database -q /usr/share/applications 2>/dev/null || true; fi\n" +
            "exit 0\n";

        // Dependencies using SONAME & binary paths (works identically on Fedora, RHEL, Rocky, and openSUSE)
        const int RPMSENSE_LESS = 0x02;
        const int RPMSENSE_EQUAL = 0x08;
        const int RPMSENSE_RPMLIB = 0x01000000 | RPMSENSE_LESS | RPMSENSE_EQUAL;

        var reqs = new (string Name, int Flags, string Ver)[]
        {
            ("/bin/sh", 0, ""),
            ("/usr/bin/pactl", 0, ""),
            ("libICE.so.6()(64bit)", 0, ""),
            ("libSM.so.6()(64bit)", 0, ""),
            ("libX11.so.6()(64bit)", 0, ""),
            ("libXext.so.6()(64bit)", 0, ""),
            ("libXcursor.so.1()(64bit)", 0, ""),
            ("libXi.so.6()(64bit)", 0, ""),
            ("libXrandr.so.2()(64bit)", 0, ""),
            ("libXrender.so.1()(64bit)", 0, ""),
            ("libfontconfig.so.1()(64bit)", 0, ""),
            ("libfreetype.so.6()(64bit)", 0, ""),
            ("libpulse-simple.so.0()(64bit)", 0, ""),
            ("libpulse.so.0()(64bit)", 0, ""),
            ("libz.so.1()(64bit)", 0, ""),
            ("rpmlib(CompressedFileNames)", RPMSENSE_RPMLIB, "3.0.4-1"),
            ("rpmlib(FileDigests)", RPMSENSE_RPMLIB, "4.6.0-1"),
            ("rpmlib(PayloadFilesHavePrefix)", RPMSENSE_RPMLIB, "4.0-1")
        };

        var mainTags = new List<RpmTagEntry>
        {
            MakeRpmStringArray(100, ["C"]), // HEADERI18NTABLE
            MakeRpmString(1000, "solovoice-ai"),
            MakeRpmString(1001, version),
            MakeRpmString(1002, "1"),
            MakeRpmI18nString(1004, "Real-time neural target-speaker voice isolation and virtual microphone"),
            MakeRpmI18nString(1005, "SoloVoice AI isolates your registered voice in real time at 48 kHz using a 12-second voiceprint enrollment (WeSpeaker ResNet34 + VoxLock TSE-BSRNN + RNNoise) and creates a native PipeWire / PulseAudio virtual microphone."),
            MakeRpmInt32(1006, [FixedUnixMtime]),
            MakeRpmString(1007, "solovoice-build"),
            MakeRpmInt32(1009, [(int)Math.Min(int.MaxValue, totalInstalledSize)]),
            MakeRpmString(1014, "MIT"),
            MakeRpmString(1015, "YulianSer"),
            MakeRpmI18nString(1016, "Applications/Multimedia"),
            MakeRpmString(1020, "https://github.com/YulianSer/SoloVoice-AI"),
            MakeRpmString(1021, "linux"),
            MakeRpmString(1022, "x86_64"),
            MakeRpmString(1024, postInScript),
            MakeRpmString(1025, preUnScript),
            MakeRpmString(1026, postUnScript),
            MakeRpmInt32(1028, fileSizes),
            MakeRpmInt16(1030, fileModes),
            MakeRpmInt16(1033, fileRdevs),
            MakeRpmInt32(1034, fileMtimes),
            MakeRpmStringArray(1035, fileDigests),
            MakeRpmStringArray(1036, fileLinkTos),
            MakeRpmInt32(1037, fileFlags),
            MakeRpmStringArray(1039, fileUsers),
            MakeRpmStringArray(1040, fileGroups),
            MakeRpmStringArray(1047, ["solovoice-ai", "solovoice-ai(x86-64)"]),
            MakeRpmInt32(1048, reqs.Select(r => r.Flags).ToArray()),
            MakeRpmStringArray(1049, reqs.Select(r => r.Name).ToArray()),
            MakeRpmStringArray(1050, reqs.Select(r => r.Ver).ToArray()),
            MakeRpmString(1086, "/bin/sh"), // POSTINPROG
            MakeRpmString(1087, "/bin/sh"), // PREUNPROG
            MakeRpmString(1088, "/bin/sh"), // POSTUNPROG
            MakeRpmInt32(1095, fileDevices),
            MakeRpmInt32(1096, fileInodes),
            MakeRpmStringArray(1097, fileLangs),
            MakeRpmInt32(1112, [RPMSENSE_EQUAL, RPMSENSE_EQUAL]),
            MakeRpmStringArray(1113, [$"{version}-1", $"{version}-1"]),
            MakeRpmInt32(1116, dirIndexes),
            MakeRpmStringArray(1117, baseNames),
            MakeRpmStringArray(1118, dirNamesList.ToArray()),
            MakeRpmString(1124, "cpio"),
            MakeRpmString(1125, "gzip"),
            MakeRpmString(1126, "9"),
            MakeRpmInt64(5009, [totalInstalledSize]),
            MakeRpmInt32(5011, [8]) // PGPHASHALGO_SHA256 = 8
        };

        byte[] mainHeader = BuildRpmHeader(regionTag: 63, mainTags);

        // 3. Build Signature Header (Immutable v4 Signature Header with Region Tag 62)
        string headerSha1Hex = Convert.ToHexStringLower(SHA1.HashData(mainHeader));
        string headerSha256Hex = Convert.ToHexStringLower(SHA256.HashData(mainHeader));

        byte[] md5Combined;
        using (var md5 = IncrementalHash.CreateHash(HashAlgorithmName.MD5))
        {
            md5.AppendData(mainHeader);
            md5.AppendData(compressedCpio);
            md5Combined = md5.GetHashAndReset();
        }

        long headerPlusPayload = (long)mainHeader.Length + compressedCpio.Length;
        var sigTags = new List<RpmTagEntry>
        {
            MakeRpmString(269, headerSha1Hex),   // RPMSIGTAG_SHA1
            MakeRpmString(273, headerSha256Hex), // RPMSIGTAG_SHA256
            MakeRpmInt32(1000, [(int)Math.Min(int.MaxValue, headerPlusPayload)]), // RPMSIGTAG_SIZE
            MakeRpmBin(1004, md5Combined),       // RPMSIGTAG_MD5
            MakeRpmInt32(1007, [uncompressedCpio.Length]) // RPMSIGTAG_PAYLOADSIZE
        };

        byte[] sigHeader = BuildRpmHeader(regionTag: 62, sigTags);

        // 4. Write 96-byte Lead + 8-byte-aligned Signature Header + Main Header + gzip cpio
        using var outFs = new FileStream(rpmPath, FileMode.Create, FileAccess.Write, FileShare.None);
        byte[] lead = new byte[96];
        lead[0] = 0xED; lead[1] = 0xAB; lead[2] = 0xEE; lead[3] = 0xDB;
        lead[4] = 0x03; lead[5] = 0x00; // RPM v3.0 lead (standard for RPM v4 packages)
        lead[6] = 0x00; lead[7] = 0x00; // Binary package
        lead[8] = 0x00; lead[9] = 0x01; // Arch: x86_64 = 1
        byte[] pkgLabel = Utf8NoBom.GetBytes($"solovoice-ai-{version}-1");
        Array.Copy(pkgLabel, 0, lead, 10, Math.Min(65, pkgLabel.Length));
        lead[76] = 0x00; lead[77] = 0x01; // OS: Linux = 1
        lead[78] = 0x00; lead[79] = 0x05; // Signature type: RPMSIGTYPE_HEADERSIG = 5

        outFs.Write(lead);
        outFs.Write(sigHeader);
        int sigPad = (8 - (sigHeader.Length % 8)) % 8;
        if (sigPad > 0)
            outFs.Write(new byte[sigPad]);

        outFs.Write(mainHeader);
        outFs.Write(compressedCpio);
    }

    private static void WriteCpioEntry(Stream stream, string name, int inode, int mode, int nlink, int mtime, byte[] content)
    {
        byte[] nameBytes = Utf8NoBom.GetBytes(name);
        int nameSizeWithNul = nameBytes.Length + 1;

        string hdr = string.Concat(
            "070701",
            inode.ToString("X8"),
            mode.ToString("X8"),
            0.ToString("X8"), // uid
            0.ToString("X8"), // gid
            nlink.ToString("X8"),
            mtime.ToString("X8"),
            content.Length.ToString("X8"),
            0.ToString("X8"), // devmajor
            0.ToString("X8"), // devminor
            0.ToString("X8"), // rdevmajor
            0.ToString("X8"), // rdevminor
            nameSizeWithNul.ToString("X8"),
            0.ToString("X8")); // check

        byte[] hdrBytes = Encoding.ASCII.GetBytes(hdr);
        if (hdrBytes.Length != 110)
            throw new InvalidOperationException($"Invalid cpio header size: {hdrBytes.Length}");

        stream.Write(hdrBytes);
        stream.Write(nameBytes);
        stream.WriteByte(0);

        int hdrPad = (4 - ((110 + nameSizeWithNul) % 4)) % 4;
        for (int i = 0; i < hdrPad; i++)
            stream.WriteByte(0);

        if (content.Length > 0)
        {
            stream.Write(content);
            int dataPad = (4 - (content.Length % 4)) % 4;
            for (int i = 0; i < dataPad; i++)
                stream.WriteByte(0);
        }
    }

    private static byte[] BuildRpmHeader(int regionTag, List<RpmTagEntry> tags)
    {
        var sorted = tags.OrderBy(t => t.Tag).ToList();
        using var dataMs = new MemoryStream();
        var offsets = new int[sorted.Count];

        for (int i = 0; i < sorted.Count; i++)
        {
            int align = sorted[i].Alignment;
            if (align > 1)
            {
                int pad = (align - (int)(dataMs.Length % align)) % align;
                for (int p = 0; p < pad; p++)
                    dataMs.WriteByte(0);
            }
            offsets[i] = (int)dataMs.Length;
            dataMs.Write(sorted[i].Data);
        }

        // Immutable region trailer (16 bytes at end of data store)
        int regionOffset = (int)dataMs.Length;
        int totalIndexEntries = sorted.Count + 1;
        Span<byte> trailer = stackalloc byte[16];
        BinaryPrimitives.WriteInt32BigEndian(trailer[0..4], regionTag);
        BinaryPrimitives.WriteInt32BigEndian(trailer[4..8], 7); // BIN
        BinaryPrimitives.WriteInt32BigEndian(trailer[8..12], -(totalIndexEntries * 16));
        BinaryPrimitives.WriteInt32BigEndian(trailer[12..16], 16);
        dataMs.Write(trailer);

        byte[] storeBytes = dataMs.ToArray();
        using var outMs = new MemoryStream();
        outMs.Write([0x8E, 0xAD, 0xE8, 0x01, 0x00, 0x00, 0x00, 0x00]);

        Span<byte> counts = stackalloc byte[8];
        BinaryPrimitives.WriteInt32BigEndian(counts[0..4], totalIndexEntries);
        BinaryPrimitives.WriteInt32BigEndian(counts[4..8], storeBytes.Length);
        outMs.Write(counts);

        // Index[0] = region tag entry
        Span<byte> idxBuf = stackalloc byte[16];
        BinaryPrimitives.WriteInt32BigEndian(idxBuf[0..4], regionTag);
        BinaryPrimitives.WriteInt32BigEndian(idxBuf[4..8], 7);
        BinaryPrimitives.WriteInt32BigEndian(idxBuf[8..12], regionOffset);
        BinaryPrimitives.WriteInt32BigEndian(idxBuf[12..16], 16);
        outMs.Write(idxBuf);

        for (int i = 0; i < sorted.Count; i++)
        {
            BinaryPrimitives.WriteInt32BigEndian(idxBuf[0..4], sorted[i].Tag);
            BinaryPrimitives.WriteInt32BigEndian(idxBuf[4..8], sorted[i].Type);
            BinaryPrimitives.WriteInt32BigEndian(idxBuf[8..12], offsets[i]);
            BinaryPrimitives.WriteInt32BigEndian(idxBuf[12..16], sorted[i].Count);
            outMs.Write(idxBuf);
        }

        outMs.Write(storeBytes);
        return outMs.ToArray();
    }

    private static RpmTagEntry MakeRpmInt16(int tag, short[] values)
    {
        byte[] buf = new byte[values.Length * 2];
        for (int i = 0; i < values.Length; i++)
            BinaryPrimitives.WriteInt16BigEndian(buf.AsSpan(i * 2, 2), values[i]);
        return new RpmTagEntry(tag, 3, values.Length, buf, 2);
    }

    private static RpmTagEntry MakeRpmInt32(int tag, int[] values)
    {
        byte[] buf = new byte[values.Length * 4];
        for (int i = 0; i < values.Length; i++)
            BinaryPrimitives.WriteInt32BigEndian(buf.AsSpan(i * 4, 4), values[i]);
        return new RpmTagEntry(tag, 4, values.Length, buf, 4);
    }

    private static RpmTagEntry MakeRpmInt64(int tag, long[] values)
    {
        byte[] buf = new byte[values.Length * 8];
        for (int i = 0; i < values.Length; i++)
            BinaryPrimitives.WriteInt64BigEndian(buf.AsSpan(i * 8, 8), values[i]);
        return new RpmTagEntry(tag, 5, values.Length, buf, 8);
    }

    private static RpmTagEntry MakeRpmString(int tag, string val)
    {
        byte[] utf8 = Utf8NoBom.GetBytes(val);
        byte[] buf = new byte[utf8.Length + 1];
        Array.Copy(utf8, buf, utf8.Length);
        return new RpmTagEntry(tag, 6, 1, buf, 1);
    }

    private static RpmTagEntry MakeRpmBin(int tag, byte[] data)
        => new(tag, 7, data.Length, data, 1);

    private static RpmTagEntry MakeRpmStringArray(int tag, string[] values)
    {
        using var ms = new MemoryStream();
        foreach (string s in values)
        {
            ms.Write(Utf8NoBom.GetBytes(s));
            ms.WriteByte(0);
        }
        return new RpmTagEntry(tag, 8, values.Length, ms.ToArray(), 1);
    }

    private static RpmTagEntry MakeRpmI18nString(int tag, string val)
    {
        byte[] utf8 = Utf8NoBom.GetBytes(val);
        byte[] buf = new byte[utf8.Length + 1];
        Array.Copy(utf8, buf, utf8.Length);
        return new RpmTagEntry(tag, 9, 1, buf, 1);
    }

    private static void VerifyRpmPackage(string rpmPath)
    {
        using var fs = File.OpenRead(rpmPath);
        byte[] lead = new byte[96];
        fs.ReadExactly(lead);
        if (lead[0] != 0xED || lead[1] != 0xAB || lead[2] != 0xEE || lead[3] != 0xDB)
            throw new InvalidDataException("RPM verification failed: invalid lead magic.");

        byte[] hdrHead = new byte[16];
        fs.ReadExactly(hdrHead);
        if (hdrHead[0] != 0x8E || hdrHead[1] != 0xAD || hdrHead[2] != 0xE8 || hdrHead[3] != 0x01)
            throw new InvalidDataException("RPM verification failed: invalid signature header magic.");

        int sigEntries = BinaryPrimitives.ReadInt32BigEndian(hdrHead.AsSpan(8, 4));
        int sigDataLen = BinaryPrimitives.ReadInt32BigEndian(hdrHead.AsSpan(12, 4));
        int sigBodyLen = sigEntries * 16 + sigDataLen;
        int sigTotalLen = 16 + sigBodyLen;
        int sigPad = (8 - (sigTotalLen % 8)) % 8;
        fs.Seek(sigBodyLen + sigPad, SeekOrigin.Current);

        fs.ReadExactly(hdrHead);
        if (hdrHead[0] != 0x8E || hdrHead[1] != 0xAD || hdrHead[2] != 0xE8 || hdrHead[3] != 0x01)
            throw new InvalidDataException("RPM verification failed: invalid main header magic.");

        int mainEntries = BinaryPrimitives.ReadInt32BigEndian(hdrHead.AsSpan(8, 4));
        int mainDataLen = BinaryPrimitives.ReadInt32BigEndian(hdrHead.AsSpan(12, 4));
        fs.Seek(mainEntries * 16 + mainDataLen, SeekOrigin.Current);

        using var gz = new GZipStream(fs, CompressionMode.Decompress);
        byte[] cpioMagic = new byte[6];
        gz.ReadExactly(cpioMagic);
        if (Encoding.ASCII.GetString(cpioMagic) != "070701")
            throw new InvalidDataException("RPM verification failed: invalid cpio payload magic.");

        Console.WriteLine($"[RPM] Verified OK ({new FileInfo(rpmPath).Length / (1024.0 * 1024.0):F2} MB)");
    }

    // =========================================================================
    // 3. UNIVERSAL LINUX (.AppImage Type-2 SquashFS 4.0) BUILDER & VERIFIER
    // =========================================================================
    private sealed class SqNode
    {
        public string Name = "";
        public bool IsDir;
        public ushort Mode; // 0755 or 0644 (lower 12 permission bits only)
        public byte[]? MemContent;
        public string? DiskPath;
        public SortedDictionary<string, SqNode> Children = new(StringComparer.Ordinal);

        public uint InodeNumber;
        public uint ParentInodeNumber;
        public uint DataBlocksStart;
        public uint FileSize;
        public uint[] BlockSizes = [];
        public ulong InodeRef;
    }

    private sealed class UncompressedMetablockBuffer
    {
        private readonly MemoryStream _raw = new();

        public int UncompressedLength => (int)_raw.Length;

        public (uint BlockByteOffset, ushort IntraOffset) CurrentRef
        {
            get
            {
                int pos = (int)_raw.Length;
                int blockIdx = pos / 8192;
                int intra = pos % 8192;
                return ((uint)(blockIdx * 8194), (ushort)intra);
            }
        }

        public void Write(ReadOnlySpan<byte> data) => _raw.Write(data);

        public byte[] PackMetablocks()
        {
            byte[] all = _raw.ToArray();
            using var outMs = new MemoryStream();
            Span<byte> hdr = stackalloc byte[2];
            int offset = 0;
            while (offset < all.Length)
            {
                int take = Math.Min(8192, all.Length - offset);
                // 0x8000 bit = uncompressed 8192-byte SquashFS 4.0 metadata block
                BinaryPrimitives.WriteUInt16LittleEndian(hdr, (ushort)(take | 0x8000));
                outMs.Write(hdr);
                outMs.Write(all, offset, take);
                offset += take;
            }
            return outMs.ToArray();
        }
    }

    private static void BuildAppImagePackage(
        string appImagePath,
        string packagingDir,
        List<(string RelUnix, string FullPath, long Size, bool IsExec)> runtimeFiles,
        byte[] launcherBytes,
        string desktopSystemText,
        byte[] metainfoBytes,
        byte[] icon64,
        byte[] icon128,
        byte[] icon256)
    {
        Console.WriteLine($"[AppImage] Building {appImagePath} ...");

        string runtimeFile = Path.Combine(packagingDir, "appimage-runtime-x86_64");
        if (!File.Exists(runtimeFile))
        {
            Console.WriteLine("[AppImage] Downloading official MIT AppImage type2-runtime (x86_64)...");
            using var http = new HttpClient();
            http.DefaultRequestHeaders.UserAgent.ParseAdd("SoloVoice-AI-Packager/1.0");
            byte[] dl = http.GetByteArrayAsync("https://github.com/AppImage/type2-runtime/releases/download/continuous/runtime-x86_64")
                            .GetAwaiter().GetResult();
            File.WriteAllBytes(runtimeFile, dl);
        }

        byte[] runtimeBytes = File.ReadAllBytes(runtimeFile);
        if (runtimeBytes.Length < 64 ||
            runtimeBytes[0] != 0x7F || runtimeBytes[1] != (byte)'E' ||
            runtimeBytes[2] != (byte)'L' || runtimeBytes[3] != (byte)'F' ||
            runtimeBytes[8] != (byte)'A' || runtimeBytes[9] != (byte)'I' || runtimeBytes[10] != 0x02)
        {
            throw new InvalidDataException("Invalid AppImage type2-runtime ELF header.");
        }

        string appImageDesktop = desktopSystemText
            .Replace("Exec=/usr/bin/solovoice-ai\n", "Exec=AppRun\n", StringComparison.Ordinal)
            .Replace("TryExec=/usr/bin/solovoice-ai\n", "", StringComparison.Ordinal);
        byte[] appImageDesktopBytes = Utf8NoBom.GetBytes(appImageDesktop);

        const ushort Perm0755 = 0x01ED; // 0755
        const ushort Perm0644 = 0x01A4; // 0644

        var root = new SqNode { Name = "", IsDir = true, Mode = Perm0755 };

        static void InsertTreeFile(SqNode rootNode, string unixRelPath, ushort mode, byte[]? mem, string? disk)
        {
            string[] parts = unixRelPath.Split('/', StringSplitOptions.RemoveEmptyEntries);
            SqNode cur = rootNode;
            for (int i = 0; i < parts.Length - 1; i++)
            {
                if (!cur.Children.TryGetValue(parts[i], out var next))
                {
                    next = new SqNode { Name = parts[i], IsDir = true, Mode = Perm0755 };
                    cur.Children[parts[i]] = next;
                }
                cur = next;
            }
            string leaf = parts[^1];
            cur.Children[leaf] = new SqNode
            {
                Name = leaf,
                IsDir = false,
                Mode = mode,
                MemContent = mem,
                DiskPath = disk
            };
        }

        InsertTreeFile(root, "AppRun", Perm0755, launcherBytes, null);
        InsertTreeFile(root, "solovoice-ai.desktop", Perm0644, appImageDesktopBytes, null);
        InsertTreeFile(root, "solovoice-ai.png", Perm0644, icon256, null);
        InsertTreeFile(root, ".DirIcon", Perm0644, icon256, null);
        InsertTreeFile(root, "usr/share/metainfo/io.github.yulianser.solovoice.metainfo.xml", Perm0644, metainfoBytes, null);
        InsertTreeFile(root, "usr/share/icons/hicolor/64x64/apps/solovoice-ai.png", Perm0644, icon64, null);
        InsertTreeFile(root, "usr/share/icons/hicolor/128x128/apps/solovoice-ai.png", Perm0644, icon128, null);
        InsertTreeFile(root, "usr/share/icons/hicolor/256x256/apps/solovoice-ai.png", Perm0644, icon256, null);

        foreach (var rf in runtimeFiles)
        {
            InsertTreeFile(root, "opt/solovoice-ai/" + rf.RelUnix, rf.IsExec ? Perm0755 : Perm0644, null, rf.FullPath);
        }

        // Assign 1-based InodeNumbers in BFS order so siblings in every directory have consecutive inode numbers
        uint nextInode = 1;
        var bfs = new Queue<SqNode>();
        root.InodeNumber = nextInode++;
        bfs.Enqueue(root);
        var allNodes = new List<SqNode>();
        while (bfs.Count > 0)
        {
            var n = bfs.Dequeue();
            allNodes.Add(n);
            foreach (var child in n.Children.Values)
            {
                child.InodeNumber = nextInode++;
                child.ParentInodeNumber = n.InodeNumber;
                bfs.Enqueue(child);
            }
        }
        uint totalInodes = nextInode - 1;
        root.ParentInodeNumber = totalInodes + 1;

        byte[] squashFsImage = BuildSquashFs4Image(root, allNodes, totalInodes);

        using var outFs = new FileStream(appImagePath, FileMode.Create, FileAccess.Write, FileShare.None);
        outFs.Write(runtimeBytes);
        outFs.Write(squashFsImage);

        if (!OperatingSystem.IsWindows())
        {
            File.SetUnixFileMode(appImagePath,
                UnixFileMode.UserRead | UnixFileMode.UserWrite | UnixFileMode.UserExecute |
                UnixFileMode.GroupRead | UnixFileMode.GroupExecute |
                UnixFileMode.OtherRead | UnixFileMode.OtherExecute);
        }
    }

    private static byte[] BuildSquashFs4Image(SqNode root, List<SqNode> bfsNodes, uint totalInodes)
    {
        const int DataBlockSize = 131072; // 128 KB (2^17)
        const ushort BlockLog = 17;
        const uint UncompressedDataBlockBit = 1u << 24;

        using var imgMs = new MemoryStream();
        // Reserve 96-byte SquashFS 4.0 superblock
        imgMs.Write(new byte[96]);

        // 1. Compress & write all regular file data blocks
        byte[] chunkBuf = new byte[DataBlockSize];
        foreach (var node in bfsNodes)
        {
            if (node.IsDir)
                continue;

            byte[] raw = node.MemContent ?? File.ReadAllBytes(node.DiskPath!);
            node.FileSize = (uint)raw.Length;
            node.DataBlocksStart = (uint)imgMs.Position;

            if (raw.Length == 0)
            {
                node.BlockSizes = [];
                continue;
            }

            int numBlocks = (raw.Length + DataBlockSize - 1) / DataBlockSize;
            node.BlockSizes = new uint[numBlocks];
            for (int b = 0; b < numBlocks; b++)
            {
                int off = b * DataBlockSize;
                int len = Math.Min(DataBlockSize, raw.Length - off);

                using var zMs = new MemoryStream();
                using (var z = new ZLibStream(zMs, CompressionLevel.Optimal, leaveOpen: true))
                {
                    z.Write(raw, off, len);
                }
                byte[] comp = zMs.ToArray();
                if (comp.Length < len)
                {
                    imgMs.Write(comp);
                    node.BlockSizes[b] = (uint)comp.Length;
                }
                else
                {
                    imgMs.Write(raw, off, len);
                    node.BlockSizes[b] = (uint)len | UncompressedDataBlockBit;
                }
            }
        }

        // 2. Build Inode Table & Directory Table bottom-up (reverse BFS guarantees children precede parents)
        var inodeMeta = new UncompressedMetablockBuffer();
        var dirMeta = new UncompressedMetablockBuffer();
        Span<byte> hdr = stackalloc byte[32];
        Span<byte> bsz = stackalloc byte[4];
        Span<byte> dh = stackalloc byte[12];
        Span<byte> de = stackalloc byte[8];
        Span<byte> dirInode = stackalloc byte[32];

        for (int idx = bfsNodes.Count - 1; idx >= 0; idx--)
        {
            var node = bfsNodes[idx];
            if (!node.IsDir)
            {
                var (blkOff, intraOff) = inodeMeta.CurrentRef;
                node.InodeRef = ((ulong)blkOff << 16) | intraOff;

                hdr.Clear();
                BinaryPrimitives.WriteUInt16LittleEndian(hdr[0..2], 2); // Basic File Inode = 2
                BinaryPrimitives.WriteUInt16LittleEndian(hdr[2..4], node.Mode);
                BinaryPrimitives.WriteUInt16LittleEndian(hdr[4..6], 0); // uid idx 0
                BinaryPrimitives.WriteUInt16LittleEndian(hdr[6..8], 0); // gid idx 0
                BinaryPrimitives.WriteUInt32LittleEndian(hdr[8..12], (uint)FixedUnixMtime);
                BinaryPrimitives.WriteUInt32LittleEndian(hdr[12..16], node.InodeNumber);
                BinaryPrimitives.WriteUInt32LittleEndian(hdr[16..20], node.DataBlocksStart);
                BinaryPrimitives.WriteUInt32LittleEndian(hdr[20..24], 0xFFFFFFFFu); // No fragment
                BinaryPrimitives.WriteUInt32LittleEndian(hdr[24..28], 0); // Fragment offset 0
                BinaryPrimitives.WriteUInt32LittleEndian(hdr[28..32], node.FileSize);
                inodeMeta.Write(hdr);

                foreach (uint sz in node.BlockSizes)
                {
                    BinaryPrimitives.WriteUInt32LittleEndian(bsz, sz);
                    inodeMeta.Write(bsz);
                }
            }
            else
            {
                var (dirBlkOff, dirIntraOff) = dirMeta.CurrentRef;
                int dirStartUncomp = dirMeta.UncompressedLength;

                // Group sorted children into SquashFS directory headers sharing InodeRef upper block offset
                var children = node.Children.Values.ToList();
                int cPos = 0;
                while (cPos < children.Count)
                {
                    uint grpStartBlock = (uint)(children[cPos].InodeRef >> 16);
                    uint grpBaseInode = children[cPos].InodeNumber;
                    int grpEnd = cPos + 1;
                    while (grpEnd < children.Count &&
                           (grpEnd - cPos) < 256 &&
                           (uint)(children[grpEnd].InodeRef >> 16) == grpStartBlock &&
                           Math.Abs((long)children[grpEnd].InodeNumber - grpBaseInode) <= 32767)
                    {
                        grpEnd++;
                    }

                    int grpCount = grpEnd - cPos;
                    BinaryPrimitives.WriteUInt32LittleEndian(dh[0..4], (uint)(grpCount - 1));
                    BinaryPrimitives.WriteUInt32LittleEndian(dh[4..8], grpStartBlock);
                    BinaryPrimitives.WriteUInt32LittleEndian(dh[8..12], grpBaseInode);
                    dirMeta.Write(dh);

                    for (int k = cPos; k < grpEnd; k++)
                    {
                        var ch = children[k];
                        byte[] nameBytes = Utf8NoBom.GetBytes(ch.Name);
                        ushort chIntra = (ushort)(ch.InodeRef & 0xFFFF);
                        short inodeDelta = checked((short)((long)ch.InodeNumber - grpBaseInode));
                        ushort chType = ch.IsDir ? (ushort)1 : (ushort)2;

                        BinaryPrimitives.WriteUInt16LittleEndian(de[0..2], chIntra);
                        BinaryPrimitives.WriteInt16LittleEndian(de[2..4], inodeDelta);
                        BinaryPrimitives.WriteUInt16LittleEndian(de[4..6], chType);
                        BinaryPrimitives.WriteUInt16LittleEndian(de[6..8], (ushort)(nameBytes.Length - 1));
                        dirMeta.Write(de);
                        dirMeta.Write(nameBytes);
                    }

                    cPos = grpEnd;
                }

                int dirBytesLen = dirMeta.UncompressedLength - dirStartUncomp;
                uint nlink = (uint)(2 + children.Count(c => c.IsDir));

                var (inBlkOff, inIntraOff) = inodeMeta.CurrentRef;
                node.InodeRef = ((ulong)inBlkOff << 16) | inIntraOff;

                dirInode.Clear();
                BinaryPrimitives.WriteUInt16LittleEndian(dirInode[0..2], 1); // Basic Directory Inode = 1
                BinaryPrimitives.WriteUInt16LittleEndian(dirInode[2..4], node.Mode);
                BinaryPrimitives.WriteUInt16LittleEndian(dirInode[4..6], 0);
                BinaryPrimitives.WriteUInt16LittleEndian(dirInode[6..8], 0);
                BinaryPrimitives.WriteUInt32LittleEndian(dirInode[8..12], (uint)FixedUnixMtime);
                BinaryPrimitives.WriteUInt32LittleEndian(dirInode[12..16], node.InodeNumber);
                BinaryPrimitives.WriteUInt32LittleEndian(dirInode[16..20], dirBlkOff);
                BinaryPrimitives.WriteUInt32LittleEndian(dirInode[20..24], nlink);
                BinaryPrimitives.WriteUInt16LittleEndian(dirInode[24..26], checked((ushort)(dirBytesLen + 3)));
                BinaryPrimitives.WriteUInt16LittleEndian(dirInode[26..28], dirIntraOff);
                BinaryPrimitives.WriteUInt32LittleEndian(dirInode[28..32], node.ParentInodeNumber);
                inodeMeta.Write(dirInode);
            }
        }

        ulong inodeTableStart = (ulong)imgMs.Position;
        imgMs.Write(inodeMeta.PackMetablocks());

        ulong dirTableStart = (ulong)imgMs.Position;
        imgMs.Write(dirMeta.PackMetablocks());

        // 3. ID Table (1 entry: UID/GID 0 = root)
        ulong idMetablockPos = (ulong)imgMs.Position;
        var idMeta = new UncompressedMetablockBuffer();
        Span<byte> rootIdBytes = stackalloc byte[4];
        BinaryPrimitives.WriteUInt32LittleEndian(rootIdBytes, 0u);
        idMeta.Write(rootIdBytes);
        imgMs.Write(idMeta.PackMetablocks());

        ulong idTableStart = (ulong)imgMs.Position;
        Span<byte> idPtr = stackalloc byte[8];
        BinaryPrimitives.WriteUInt64LittleEndian(idPtr, idMetablockPos);
        imgMs.Write(idPtr);

        ulong bytesUsed = (ulong)imgMs.Position;

        // Pad SquashFS image to 4096-byte boundary as required by Linux kernel / squashfuse
        int pad4k = (int)((4096 - (bytesUsed % 4096)) % 4096);
        if (pad4k > 0)
            imgMs.Write(new byte[pad4k]);

        // 4. Write 96-byte SquashFS 4.0 Superblock at offset 0
        // Flags: SQUASHFS_NOI (0x0001) | SQUASHFS_NO_FRAG (0x0010) | SQUASHFS_NO_XATTR (0x0200) = 0x0211
        Span<byte> sb = stackalloc byte[96];
        BinaryPrimitives.WriteUInt32LittleEndian(sb[0..4], 0x73717368u); // "hsqs"
        BinaryPrimitives.WriteUInt32LittleEndian(sb[4..8], totalInodes);
        BinaryPrimitives.WriteUInt32LittleEndian(sb[8..12], (uint)FixedUnixMtime);
        BinaryPrimitives.WriteUInt32LittleEndian(sb[12..16], DataBlockSize);
        BinaryPrimitives.WriteUInt32LittleEndian(sb[16..20], 0u); // 0 fragments
        BinaryPrimitives.WriteUInt16LittleEndian(sb[20..22], 1);  // ZLIB compression = 1
        BinaryPrimitives.WriteUInt16LittleEndian(sb[22..24], BlockLog);
        BinaryPrimitives.WriteUInt16LittleEndian(sb[24..26], 0x0211);
        BinaryPrimitives.WriteUInt16LittleEndian(sb[26..28], 1);  // 1 UID/GID entry
        BinaryPrimitives.WriteUInt16LittleEndian(sb[28..30], 4);  // SquashFS v4.0
        BinaryPrimitives.WriteUInt16LittleEndian(sb[30..32], 0);
        BinaryPrimitives.WriteUInt64LittleEndian(sb[32..40], root.InodeRef);
        BinaryPrimitives.WriteUInt64LittleEndian(sb[40..48], bytesUsed);
        BinaryPrimitives.WriteUInt64LittleEndian(sb[48..56], idTableStart);
        BinaryPrimitives.WriteUInt64LittleEndian(sb[56..64], ulong.MaxValue); // No xattr table
        BinaryPrimitives.WriteUInt64LittleEndian(sb[64..72], inodeTableStart);
        BinaryPrimitives.WriteUInt64LittleEndian(sb[72..80], dirTableStart);
        BinaryPrimitives.WriteUInt64LittleEndian(sb[80..88], ulong.MaxValue); // No fragment table
        BinaryPrimitives.WriteUInt64LittleEndian(sb[88..96], ulong.MaxValue); // No export lookup table

        imgMs.Position = 0;
        imgMs.Write(sb);
        return imgMs.ToArray();
    }

    private static void VerifyAppImagePackage(string appImagePath, string packagingDir)
    {
        long runtimeLen = new FileInfo(Path.Combine(packagingDir, "appimage-runtime-x86_64")).Length;
        using var fs = File.OpenRead(appImagePath);

        byte[] elfHdr = new byte[12];
        fs.ReadExactly(elfHdr);
        if (elfHdr[0] != 0x7F || elfHdr[8] != (byte)'A' || elfHdr[9] != (byte)'I' || elfHdr[10] != 0x02)
            throw new InvalidDataException("AppImage verification failed: missing ELF + AI\\x02 Type-2 header.");

        // Slice SquashFS image starting right after ELF runtime and verify via independent DiscUtils SquashFS reader
        byte[] sqBytes = new byte[fs.Length - runtimeLen];
        fs.Position = runtimeLen;
        fs.ReadExactly(sqBytes);

        if (Encoding.ASCII.GetString(sqBytes, 0, 4) != "hsqs")
            throw new InvalidDataException("AppImage verification failed: missing SquashFS 'hsqs' superblock.");

        using var sqStream = new MemoryStream(sqBytes, writable: false);
        using var reader = new SquashFileSystemReader(sqStream);

        if (!reader.FileExists("AppRun") ||
            !reader.FileExists("solovoice-ai.desktop") ||
            !reader.FileExists(@"opt\solovoice-ai\SoloVoice") ||
            !reader.FileExists(@"opt\solovoice-ai\librnnoise.so") ||
            !reader.FileExists(@"opt\solovoice-ai\Models\chunk_q8_mlp.onnx"))
        {
            throw new InvalidDataException("AppImage verification failed: missing expected files in SquashFS.");
        }

        var appRunInfo = reader.GetUnixFileInfo("AppRun");
        var binInfo = reader.GetUnixFileInfo(@"opt\solovoice-ai\SoloVoice");
        if ((appRunInfo.Permissions & UnixFilePermissions.OwnerExecute) == 0 ||
            (binInfo.Permissions & UnixFilePermissions.OwnerExecute) == 0)
        {
            throw new InvalidDataException("AppImage verification failed: AppRun or SoloVoice missing +x permission.");
        }

        // Decompress & read back ELF binary inside SquashFS to prove ZLib data block integrity
        using (Stream binStream = reader.OpenFile(@"opt\solovoice-ai\SoloVoice", FileMode.Open, FileAccess.Read))
        {
            byte[] magic = new byte[4];
            binStream.ReadExactly(magic);
            if (magic[0] != 0x7F || magic[1] != (byte)'E' || magic[2] != (byte)'L' || magic[3] != (byte)'F')
                throw new InvalidDataException("AppImage verification failed: SoloVoice inside SquashFS corrupt.");
        }

        Console.WriteLine($"[AppImage] Verified OK ({new FileInfo(appImagePath).Length / (1024.0 * 1024.0):F2} MB)");
    }

    // =========================================================================
    // HELPERS
    // =========================================================================
    private static byte[] GetItemBytes(PackagedItem item)
        => item.Content ?? File.ReadAllBytes(item.LocalSourcePath!);

    private static string ReadLfString(string path)
        => File.ReadAllText(path, Encoding.UTF8).TrimStart('\uFEFF').Replace("\r\n", "\n").Replace('\r', '\n');

    private static byte[] ReadLfBytes(string path)
        => Utf8NoBom.GetBytes(ReadLfString(path));

    private static string BuildDebianCopyright(string version) =>
        $"Format: https://www.debian.org/doc/packaging-manuals/copyright-format/1.0/\n" +
        $"Upstream-Name: SoloVoice AI\n" +
        $"Upstream-Contact: YulianSer <https://github.com/YulianSer/SoloVoice-AI>\n" +
        $"Source: https://github.com/YulianSer/SoloVoice-AI\n\n" +
        $"Files: *\n" +
        $"Copyright: 2026 YulianSer\n" +
        $"License: MIT\n" +
        $" Permission is hereby granted, free of charge, to any person obtaining a copy\n" +
        $" of this software and associated documentation files (the \"Software\"), to deal\n" +
        $" in the Software without restriction, including without limitation the rights\n" +
        $" to use, copy, modify, merge, publish, distribute, sublicense, and/or sell\n" +
        $" copies of the Software, and to permit persons to whom the Software is\n" +
        $" furnished to do so, subject to the following conditions:\n" +
        $" .\n" +
        $" The above copyright notice and this permission notice shall be included in all\n" +
        $" copies or substantial portions of the Software.\n\n" +
        $"Comment:\n" +
        $" SoloVoice AI v{version} uses strictly open-source components:\n" +
        $" - Avalonia UI (MIT License)\n" +
        $" - Microsoft ONNX Runtime (MIT License)\n" +
        $" - Xiph.Org RNNoise (BSD 3-Clause License)\n" +
        $" - WeSpeaker ResNet34 Speaker Encoder (Apache License 2.0)\n";
}
