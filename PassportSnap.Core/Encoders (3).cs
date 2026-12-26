using SkiaSharp;

namespace PassportSnap.Core;

public sealed record EncodedImage(byte[] Data, string Extension, string MimeType)
{
    public long ByteSize => Data.LongLength;
}

/// <summary>JPEG/PNG encoding with real DPI metadata and size-targeted JPEG compression.</summary>
public static class Encoders
{
    public const int MinQuality = 25;

    public static EncodedImage Jpeg(SKBitmap bitmap, int quality, int dpi)
    {
        quality = Math.Clamp(quality, 1, 100);
        using var image = SKImage.FromBitmap(bitmap);
        using var data = image.Encode(SKEncodedImageFormat.Jpeg, quality)
            ?? throw new InvalidOperationException("JPEG encoding failed.");
        var bytes = data.ToArray();
        return new EncodedImage(Jfif.WriteDpi(bytes, dpi), ".jpg", "image/jpeg");
    }

    /// <summary>Highest JPEG quality that fits under <paramref name="maxBytes"/>.</summary>
    public static EncodedImage JpegUnder(SKBitmap bitmap, long maxBytes, int dpi)
    {
        var best = Jpeg(bitmap, MinQuality, dpi);
        int lo = MinQuality, hi = 95;
        var top = Jpeg(bitmap, hi, dpi);
        if (top.ByteSize <= maxBytes) return top;
        best = top;
        while (lo <= hi)
        {
            int mid = (lo + hi) / 2;
            var candidate = Jpeg(bitmap, mid, dpi);
            if (candidate.ByteSize <= maxBytes)
            {
                best = candidate;
                lo = mid + 1;
            }
            else
            {
                hi = mid - 1;
            }
        }
        if (best.ByteSize > maxBytes) best = Jpeg(bitmap, 1, dpi);
        return best;
    }

    public static EncodedImage Png(SKBitmap bitmap, int dpi)
    {
        using var image = SKImage.FromBitmap(bitmap);
        using var data = image.Encode(SKEncodedImageFormat.Png, 100)
            ?? throw new InvalidOperationException("PNG encoding failed.");
        return new EncodedImage(PngMetadata.WriteDpi(data.ToArray(), dpi), ".png", "image/png");
    }

    public static EncodedImage Encode(SKBitmap bitmap, string format, int dpi, long? maxBytes = null)
    {
        if (string.Equals(format, "png", StringComparison.OrdinalIgnoreCase))
            return Png(bitmap, dpi);
        return maxBytes is > 0 ? JpegUnder(bitmap, maxBytes.Value, dpi) : Jpeg(bitmap, 92, dpi);
    }
}

/// <summary>Writes JFIF density fields so the file reports a real print resolution.</summary>
public static class Jfif
{
    static readonly byte[] Marker = { 0xFF, 0xD8 };
    static readonly byte[] App0 = { 0xFF, 0xE0 };

    public static byte[] WriteDpi(byte[] jpeg, int dpi)
    {
        if (jpeg.Length < 4 || jpeg[0] != 0xFF || jpeg[1] != 0xD8) return jpeg;
        dpi = Math.Clamp(dpi, 1, 65535);

        int pos = 2;
        while (pos + 4 <= jpeg.Length && jpeg[pos] == 0xFF)
        {
            byte marker = jpeg[pos + 1];
            if (marker == 0xDA) break; // start of scan: no more headers
            int length = (jpeg[pos + 2] << 8) | jpeg[pos + 3];
            if (length < 2) break;
            if (marker == 0xE0 && length >= 16 && IsJfif(jpeg, pos + 4))
            {
                var copy = (byte[])jpeg.Clone();
                copy[pos + 11] = 1;                       // units = dots per inch
                copy[pos + 12] = (byte)(dpi >> 8);
                copy[pos + 13] = (byte)(dpi & 0xFF);
                copy[pos + 14] = (byte)(dpi >> 8);
                copy[pos + 15] = (byte)(dpi & 0xFF);
                return copy;
            }
            pos += 2 + length;
        }

        // No JFIF header: insert one right after SOI.
        var segment = new byte[]
        {
            App0[0], App0[1],
            0x00, 0x10,                                     // length 16
            (byte)'J', (byte)'F', (byte)'I', (byte)'F', 0x00,
            0x01, 0x01,                                     // version 1.1
            0x01,                                           // units: dpi
            (byte)(dpi >> 8), (byte)(dpi & 0xFF),
            (byte)(dpi >> 8), (byte)(dpi & 0xFF),
            0x00, 0x00,                                     // no thumbnail
        };
        var result = new byte[jpeg.Length + segment.Length];
        result[0] = Marker[0];
        result[1] = Marker[1];
        Buffer.BlockCopy(segment, 0, result, 2, segment.Length);
        Buffer.BlockCopy(jpeg, 2, result, 2 + segment.Length, jpeg.Length - 2);
        return result;
    }

    public static int ReadDpi(byte[] jpeg)
    {
        int pos = 2;
        while (pos + 4 <= jpeg.Length && jpeg[pos] == 0xFF)
        {
            byte marker = jpeg[pos + 1];
            if (marker == 0xDA) break;
            int length = (jpeg[pos + 2] << 8) | jpeg[pos + 3];
            if (length < 2) break;
            if (marker == 0xE0 && length >= 16 && IsJfif(jpeg, pos + 4))
                return (jpeg[pos + 12] << 8) | jpeg[pos + 13];
            pos += 2 + length;
        }
        return 0;
    }

    static bool IsJfif(byte[] data, int offset) =>
        offset + 4 < data.Length &&
        data[offset] == 'J' && data[offset + 1] == 'F' && data[offset + 2] == 'I' &&
        data[offset + 3] == 'F' && data[offset + 4] == 0;
}

/// <summary>Writes the PNG pHYs chunk (pixels per metre) so the file reports a real print resolution.</summary>
public static class PngMetadata
{
    public static byte[] WriteDpi(byte[] png, int dpi)
    {
        if (png.Length < 33) return png;
        int perMeter = (int)Math.Round(dpi / 0.0254);

        int pos = 8; // skip signature
        var chunks = new List<(string Type, byte[] Body)>();
        int idatIndex = -1;
        while (pos + 8 <= png.Length)
        {
            int length = ReadInt(png, pos);
            if (length < 0 || pos + 12 + length > png.Length) break;
            string type = System.Text.Encoding.ASCII.GetString(png, pos + 4, 4);
            var body = new byte[length];
            Buffer.BlockCopy(png, pos + 8, body, 0, length);
            if (type == "pHYs") { pos += 12 + length; continue; }
            if (type == "IDAT" && idatIndex < 0) idatIndex = chunks.Count;
            chunks.Add((type, body));
            pos += 12 + length;
            if (type == "IEND") break;
        }
        if (idatIndex < 0) return png;

        var phys = new byte[9];
        WriteInt(phys, 0, perMeter);
        WriteInt(phys, 4, perMeter);
        phys[8] = 1; // unit: metre
        chunks.Insert(idatIndex, ("pHYs", phys));

        using var ms = new MemoryStream();
        ms.Write(png, 0, 8);
        foreach (var (type, body) in chunks)
        {
            var len = new byte[4];
            WriteInt(len, 0, body.Length);
            ms.Write(len);
            var typeBytes = System.Text.Encoding.ASCII.GetBytes(type);
            ms.Write(typeBytes);
            ms.Write(body);
            uint crc = Crc32.Compute(typeBytes, body);
            var crcBytes = new byte[4];
            crcBytes[0] = (byte)(crc >> 24); crcBytes[1] = (byte)(crc >> 16);
            crcBytes[2] = (byte)(crc >> 8); crcBytes[3] = (byte)crc;
            ms.Write(crcBytes);
        }
        return ms.ToArray();
    }

    public static int ReadDpi(byte[] png)
    {
        int pos = 8;
        while (pos + 8 <= png.Length)
        {
            int length = ReadInt(png, pos);
            if (length < 0 || pos + 12 + length > png.Length) break;
            string type = System.Text.Encoding.ASCII.GetString(png, pos + 4, 4);
            if (type == "pHYs" && length >= 9)
                return (int)Math.Round(ReadInt(png, pos + 8) * 0.0254);
            pos += 12 + length;
        }
        return 0;
    }

    static int ReadInt(byte[] b, int o) => (b[o] << 24) | (b[o + 1] << 16) | (b[o + 2] << 8) | b[o + 3];
    static void WriteInt(byte[] b, int o, int v)
    {
        b[o] = (byte)(v >> 24); b[o + 1] = (byte)(v >> 16); b[o + 2] = (byte)(v >> 8); b[o + 3] = (byte)v;
    }
}

public static class Crc32
{
    static readonly uint[] Table = BuildTable();

    static uint[] BuildTable()
    {
        var table = new uint[256];
        for (uint i = 0; i < 256; i++)
        {
            uint c = i;
            for (int k = 0; k < 8; k++) c = (c & 1) != 0 ? 0xEDB88320u ^ (c >> 1) : c >> 1;
            table[i] = c;
        }
        return table;
    }

    public static uint Compute(byte[] first, byte[] second)
    {
        uint crc = 0xFFFFFFFFu;
        foreach (var b in first) crc = Table[(crc ^ b) & 0xFF] ^ (crc >> 8);
        foreach (var b in second) crc = Table[(crc ^ b) & 0xFF] ^ (crc >> 8);
        return crc ^ 0xFFFFFFFFu;
    }
}
