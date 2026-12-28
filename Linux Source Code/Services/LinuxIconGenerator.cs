using System.Buffers.Binary;
using System.IO.Compression;
#if !LINUX_PACKAGER_CLI
using Avalonia.Controls;
using Avalonia.Media.Imaging;
using Avalonia.Platform;
#endif

namespace SoloVoice.Services;

/// <summary>
/// Provides the official SoloVoice AI application and tray icons on Linux, extracting exact PNG frames
/// from SoloVoice.ico when available so Windows and Linux share the identical icon graphic.
/// </summary>
public static class LinuxIconGenerator
{
#if !LINUX_PACKAGER_CLI
    public static WindowIcon CreateWindowIcon(int size, bool active)
    {
        if (active && TryExtractPngFromEmbeddedIco(size >= 128 ? 256 : 64, out byte[]? icoPng) && icoPng != null)
        {
            using var icoMs = new MemoryStream(icoPng);
            return new WindowIcon(new Bitmap(icoMs));
        }

        byte[] png = RenderIconPngBytes(size, active);
        using var ms = new MemoryStream(png);
        return new WindowIcon(new Bitmap(ms));
    }

    private static bool TryExtractPngFromEmbeddedIco(int targetSize, out byte[]? pngBytes)
    {
        pngBytes = null;
        try
        {
            var uri = new Uri("avares://SoloVoice/Assets/SoloVoice.ico");
            if (!AssetLoader.Exists(uri))
                return false;

            using var stream = AssetLoader.Open(uri);
            using var ms = new MemoryStream();
            stream.CopyTo(ms);
            return TryExtractPngFromIcoBytes(ms.ToArray(), targetSize, out pngBytes);
        }
        catch
        {
            return false;
        }
    }
#endif

    public static bool TryExtractPngFromIcoBytes(byte[] icoBytes, int targetSize, out byte[]? pngBytes)
    {
        pngBytes = null;
        if (icoBytes.Length < 22 || icoBytes[0] != 0 || icoBytes[1] != 0 || icoBytes[2] != 1 || icoBytes[3] != 0)
            return false;

        int count = BinaryPrimitives.ReadUInt16LittleEndian(icoBytes.AsSpan(4, 2));
        int bestOffset = -1;
        int bestLen = 0;
        int bestDiff = int.MaxValue;

        for (int i = 0; i < count; i++)
        {
            int entryOff = 6 + i * 16;
            if (entryOff + 16 > icoBytes.Length)
                break;

            int w = icoBytes[entryOff] == 0 ? 256 : icoBytes[entryOff];
            int sz = BinaryPrimitives.ReadInt32LittleEndian(icoBytes.AsSpan(entryOff + 8, 4));
            int doff = BinaryPrimitives.ReadInt32LittleEndian(icoBytes.AsSpan(entryOff + 12, 4));
            if (doff < 0 || sz <= 8 || doff + sz > icoBytes.Length)
                continue;

            // Check PNG magic 89 50 4E 47
            if (icoBytes[doff] != 0x89 || icoBytes[doff + 1] != 0x50 || icoBytes[doff + 2] != 0x4E || icoBytes[doff + 3] != 0x47)
                continue;

            int diff = Math.Abs(w - targetSize);
            if (diff < bestDiff)
            {
                bestDiff = diff;
                bestOffset = doff;
                bestLen = sz;
            }
        }

        if (bestOffset < 0)
            return false;

        pngBytes = new byte[bestLen];
        Buffer.BlockCopy(icoBytes, bestOffset, pngBytes, 0, bestLen);
        return true;
    }

    public static byte[] RenderIconPngBytes(int size, bool active)
    {
        byte[] rgba = new byte[size * size * 4];

        byte r1 = active ? (byte)16 : (byte)71;
        byte g1 = active ? (byte)185 : (byte)85;
        byte b1 = active ? (byte)129 : (byte)105;

        byte r2 = active ? (byte)79 : (byte)30;
        byte g2 = active ? (byte)70 : (byte)41;
        byte b2 = active ? (byte)229 : (byte)59;

        float pad = size * 0.06f;
        float cornerR = size * 0.24f;
        float cx = size * 0.5f;

        float capHalfW = size * 0.12f;
        float capTop = size * 0.20f + capHalfW;
        float capBot = size * 0.56f - capHalfW;

        float arcCy = size * 0.50f;
        float arcRadius = size * 0.21f;
        float strokeHalf = Math.Max(1.1f, size * 0.038f);

        for (int y = 0; y < size; y++)
        {
            for (int x = 0; x < size; x++)
            {
                float px = x + 0.5f;
                float py = y + 0.5f;

                float bgDist = SdfRoundedBox(px - cx, py - cx, cx - pad, cx - pad, cornerR);
                float bgAlpha = Math.Clamp(0.5f - bgDist, 0f, 1f);
                if (bgAlpha <= 0f)
                    continue;

                float t = Math.Clamp(((px / size) + (py / size)) * 0.5f, 0f, 1f);
                float br = r1 + (r2 - r1) * t;
                float bg = g1 + (g2 - g1) * t;
                float bb = b1 + (b2 - b1) * t;

                // White microphone glyph signed distance field
                float capDist = SdfVerticalCapsule(px, py, cx, capTop, capBot, capHalfW);

                // Lower U-arc from y >= arcCy
                float dxArc = px - cx;
                float dyArc = py - arcCy;
                float arcDist = dyArc >= -0.5f
                    ? MathF.Abs(MathF.Sqrt(dxArc * dxArc + dyArc * dyArc) - arcRadius) - strokeHalf
                    : 999f;

                float stemDist = SdfVerticalCapsule(px, py, cx, arcCy + arcRadius, size * 0.80f, strokeHalf);
                float footDist = SdfHorizontalCapsule(px, py, cx - size * 0.13f, cx + size * 0.13f, size * 0.80f, strokeHalf);

                float fgDist = Math.Min(Math.Min(capDist, arcDist), Math.Min(stemDist, footDist));
                float fgAlpha = Math.Clamp(0.5f - fgDist, 0f, 1f);

                float outR = br * (1f - fgAlpha) + 255f * fgAlpha;
                float outG = bg * (1f - fgAlpha) + 255f * fgAlpha;
                float outB = bb * (1f - fgAlpha) + 255f * fgAlpha;

                int idx = (y * size + x) * 4;
                rgba[idx + 0] = (byte)Math.Clamp((int)MathF.Round(outR), 0, 255);
                rgba[idx + 1] = (byte)Math.Clamp((int)MathF.Round(outG), 0, 255);
                rgba[idx + 2] = (byte)Math.Clamp((int)MathF.Round(outB), 0, 255);
                rgba[idx + 3] = (byte)Math.Clamp((int)MathF.Round(bgAlpha * 255f), 0, 255);
            }
        }

        return EncodeRgbaToPng(size, size, rgba);
    }

    private static float SdfRoundedBox(float px, float py, float bx, float by, float r)
    {
        float qx = MathF.Abs(px) - (bx - r);
        float qy = MathF.Abs(py) - (by - r);
        float outLen = MathF.Sqrt(Math.Max(qx, 0f) * Math.Max(qx, 0f) + Math.Max(qy, 0f) * Math.Max(qy, 0f));
        float inLen = Math.Min(Math.Max(qx, qy), 0f);
        return outLen + inLen - r;
    }

    private static float SdfVerticalCapsule(float px, float py, float x0, float y0, float y1, float r)
    {
        float cy = Math.Clamp(py, y0, y1);
        float dx = px - x0;
        float dy = py - cy;
        return MathF.Sqrt(dx * dx + dy * dy) - r;
    }

    private static float SdfHorizontalCapsule(float px, float py, float x0, float x1, float y0, float r)
    {
        float cx = Math.Clamp(px, x0, x1);
        float dx = px - cx;
        float dy = py - y0;
        return MathF.Sqrt(dx * dx + dy * dy) - r;
    }

    private static byte[] EncodeRgbaToPng(int width, int height, byte[] rgba)
    {
        using var outStream = new MemoryStream();
        outStream.Write([0x89, 0x50, 0x4E, 0x47, 0x0D, 0x0A, 0x1A, 0x0A]);

        Span<byte> ihdr = stackalloc byte[13];
        BinaryPrimitives.WriteUInt32BigEndian(ihdr[0..4], (uint)width);
        BinaryPrimitives.WriteUInt32BigEndian(ihdr[4..8], (uint)height);
        ihdr[8] = 8;  // bit depth
        ihdr[9] = 6;  // RGBA
        ihdr[10] = 0; // deflate
        ihdr[11] = 0; // filter
        ihdr[12] = 0; // interlace
        WritePngChunk(outStream, "IHDR"u8, ihdr);

        byte[] rawScanlines = new byte[height * (1 + width * 4)];
        for (int y = 0; y < height; y++)
        {
            int dstOff = y * (1 + width * 4);
            rawScanlines[dstOff] = 0; // filter None
            Buffer.BlockCopy(rgba, y * width * 4, rawScanlines, dstOff + 1, width * 4);
        }

        using var idatCompressed = new MemoryStream();
        using (var zlib = new ZLibStream(idatCompressed, CompressionLevel.Optimal, leaveOpen: true))
        {
            zlib.Write(rawScanlines, 0, rawScanlines.Length);
        }
        WritePngChunk(outStream, "IDAT"u8, idatCompressed.ToArray());
        WritePngChunk(outStream, "IEND"u8, ReadOnlySpan<byte>.Empty);
        return outStream.ToArray();
    }

    private static void WritePngChunk(Stream dst, ReadOnlySpan<byte> type4, ReadOnlySpan<byte> data)
    {
        Span<byte> lenBuf = stackalloc byte[4];
        BinaryPrimitives.WriteUInt32BigEndian(lenBuf, (uint)data.Length);
        dst.Write(lenBuf);
        dst.Write(type4);
        if (!data.IsEmpty)
            dst.Write(data);

        uint crc = ComputeCrc32(type4, data);
        Span<byte> crcBuf = stackalloc byte[4];
        BinaryPrimitives.WriteUInt32BigEndian(crcBuf, crc);
        dst.Write(crcBuf);
    }

    private static uint ComputeCrc32(ReadOnlySpan<byte> a, ReadOnlySpan<byte> b)
    {
        uint crc = 0xFFFFFFFFu;
        for (int i = 0; i < a.Length; i++)
            crc = UpdateCrcByte(crc, a[i]);
        for (int i = 0; i < b.Length; i++)
            crc = UpdateCrcByte(crc, b[i]);
        return ~crc;
    }

    private static uint UpdateCrcByte(uint crc, byte val)
    {
        crc ^= val;
        for (int bit = 0; bit < 8; bit++)
            crc = (crc & 1u) != 0 ? (crc >> 1) ^ 0xEDB88320u : (crc >> 1);
        return crc;
    }
}
