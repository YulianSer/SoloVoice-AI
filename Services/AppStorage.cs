using System.IO;
using System.Text;
using System.Text.Json;
using SoloVoice.Dsp;

namespace SoloVoice.Services;

public sealed class SavedAppData
{
    public FilterSettings Settings { get; set; } = new();
    public NeuralVoiceEnrollment Enrollment { get; set; } = new();
}

internal sealed class SetupSeedPreferences
{
    public string? Language { get; set; }
    public bool StartWithWindows { get; set; }
    public bool ApplyAutostart { get; set; }
}

public static class AppStorage
{
    private static readonly object IoLock = new();

    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        WriteIndented = false // Compact fast save for neural enrollment arrays
    };

    private static string GetStorageDirectory()
    {
        try
        {
            string localAppData = Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData);
            if (!string.IsNullOrWhiteSpace(localAppData))
            {
                string dir = Path.Combine(localAppData, "SoloVoice");
                Directory.CreateDirectory(dir);
                return dir;
            }
        }
        catch { }

        return AppContext.BaseDirectory;
    }

    private static string GetStoragePath() =>
        Path.Combine(GetStorageDirectory(), "solovoice_tse_v2.json");

    private static string GetSetupSeedPath() =>
        Path.Combine(GetStorageDirectory(), "setup_seed.json");

    public static SavedAppData Load()
    {
        lock (IoLock)
        {
            string path = GetStoragePath();
            var data = LoadFromPathWithRecovery(path);

            // Merge atomic setup_seed.json written by SoloVoice_AI_Setup.exe without regex-editing neural tensors
            string seedPath = GetSetupSeedPath();
            if (File.Exists(seedPath))
            {
                try
                {
                    string seedJson = File.ReadAllText(seedPath, Encoding.UTF8);
                    var seed = JsonSerializer.Deserialize<SetupSeedPreferences>(seedJson, JsonOptions);
                    if (seed != null)
                    {
                        if (!string.IsNullOrWhiteSpace(seed.Language))
                            data.Settings.Language = seed.Language.Trim();
                        if (seed.ApplyAutostart)
                            data.Settings.StartWithWindows = seed.StartWithWindows;

                        SaveToPathAtomically(path, data);
                    }
                }
                catch { }
                finally
                {
                    try { File.Delete(seedPath); } catch { }
                }
            }

            return data;
        }
    }

    internal static SavedAppData LoadFromPathWithRecovery(string path)
    {
        var primary = TryDeserializeFile(path);
        if (primary != null)
            return primary;

        string bakPath = path + ".bak";
        var recovered = TryDeserializeFile(bakPath);
        if (recovered != null)
        {
            try { SaveToPathAtomically(path, recovered); } catch { }
            return recovered;
        }

        return new SavedAppData();
    }

    private static SavedAppData? TryDeserializeFile(string filePath)
    {
        try
        {
            if (!File.Exists(filePath))
                return null;

            string json = File.ReadAllText(filePath, Encoding.UTF8);
            if (string.IsNullOrWhiteSpace(json))
                return null;

            return JsonSerializer.Deserialize<SavedAppData>(json, JsonOptions);
        }
        catch
        {
            return null;
        }
    }

    public static void Save(FilterSettings settings, NeuralVoiceEnrollment enrollment)
    {
        var snapshot = new SavedAppData
        {
            Settings = settings.Clone(),
            Enrollment = enrollment.Clone()
        };

        lock (IoLock)
        {
            try
            {
                SaveToPathAtomically(GetStoragePath(), snapshot);
            }
            catch { }
        }
    }

    internal static void SaveToPathAtomically(string path, SavedAppData data)
    {
        string? dir = Path.GetDirectoryName(path);
        if (!string.IsNullOrEmpty(dir))
            Directory.CreateDirectory(dir);

        byte[] utf8Bytes = JsonSerializer.SerializeToUtf8Bytes(data, JsonOptions);
        string tmpPath = $"{path}.{Guid.NewGuid():N}.tmp";
        string bakPath = path + ".bak";

        try
        {
            using (var fs = new FileStream(tmpPath, FileMode.Create, FileAccess.Write, FileShare.None, 65536))
            {
                fs.Write(utf8Bytes, 0, utf8Bytes.Length);
                fs.Flush(flushToDisk: true);
            }

            if (File.Exists(path))
            {
                try
                {
                    File.Replace(tmpPath, path, bakPath, ignoreMetadataErrors: true);
                    return;
                }
                catch
                {
                    try { File.Copy(path, bakPath, overwrite: true); } catch { }
                }
            }

            File.Move(tmpPath, path, overwrite: true);
        }
        finally
        {
            if (File.Exists(tmpPath))
            {
                try { File.Delete(tmpPath); } catch { }
            }
        }
    }

    public static void DeleteSavedFiles()
    {
        lock (IoLock)
        {
            try
            {
                string localAppData = Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData);
                if (!string.IsNullOrWhiteSpace(localAppData))
                {
                    string dir = Path.Combine(localAppData, "SoloVoice");
                    if (Directory.Exists(dir))
                    {
                        foreach (string pattern in new[] { "*.json", "*.bak", "*.tmp" })
                        {
                            foreach (string file in Directory.GetFiles(dir, pattern))
                            {
                                try { File.Delete(file); } catch { }
                            }
                        }
                    }
                }
            }
            catch { }

            try
            {
                string fallback = Path.Combine(AppContext.BaseDirectory, "solovoice_tse_v2.json");
                if (File.Exists(fallback))
                    File.Delete(fallback);
                if (File.Exists(fallback + ".bak"))
                    File.Delete(fallback + ".bak");
            }
            catch { }
        }
    }
}
