using System.IO.Compression;
using GameShelf.Core.Common;
using GameShelf.Core.Interfaces;
using GameShelf.Infrastructure.Persistence;

namespace GameShelf.Infrastructure.Covers;

/// <summary>
/// Cover images live in %LocalAppData%/GameShelf/Covers as {gameId}{ext}.
/// Placeholder covers are deterministic two-colour gradients derived from the
/// title hash, written with a minimal dependency-free PNG encoder (600x900).
/// </summary>
public sealed class CoverStore : ICoverStore
{
    private static readonly string[] AllowedExtensions = [".png", ".jpg", ".jpeg", ".webp", ".bmp"];
    private readonly string _coversDirectory;

    public CoverStore(string? coversDirectory = null)
    {
        _coversDirectory = coversDirectory ?? Path.Combine(
            Path.GetDirectoryName(DatabaseOptions.GetDefaultDatabasePath())!, "Covers");
    }

    public async Task<string> ImportCoverAsync(Guid gameId, string sourceImagePath, CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(sourceImagePath) || !File.Exists(sourceImagePath))
            throw new GameValidationException("Cover image file does not exist.");
        var ext = Path.GetExtension(sourceImagePath).ToLowerInvariant();
        if (!AllowedExtensions.Contains(ext))
            throw new GameValidationException("Cover image must be PNG, JPG, WEBP or BMP.");

        Directory.CreateDirectory(_coversDirectory);
        var destination = Path.Combine(_coversDirectory, $"{gameId:N}{ext}");
        await using var source = File.OpenRead(sourceImagePath);
        await using var target = File.Create(destination);
        await source.CopyToAsync(target, cancellationToken).ConfigureAwait(false);
        return destination;
    }

    public async Task<string> GeneratePlaceholderCoverAsync(Guid gameId, string title, CancellationToken cancellationToken = default)
    {
        Directory.CreateDirectory(_coversDirectory);
        var destination = Path.Combine(_coversDirectory, $"{gameId:N}.png");
        var png = PlaceholderPng.Create(title ?? "Game", width: 600, height: 900);
        await File.WriteAllBytesAsync(destination, png, cancellationToken).ConfigureAwait(false);
        return destination;
    }

    public void DeleteCover(string? coverImagePath)
    {
        try
        {
            if (!string.IsNullOrWhiteSpace(coverImagePath) && File.Exists(coverImagePath) &&
                Path.GetFullPath(coverImagePath).StartsWith(Path.GetFullPath(_coversDirectory), StringComparison.OrdinalIgnoreCase))
                File.Delete(coverImagePath);
        }
        catch { /* best-effort cleanup */ }
    }
}

internal static class PlaceholderPng
{
    public static byte[] Create(string title, int width, int height)
    {
        var hash = 2166136261u;
        foreach (var c in title) { hash ^= c; hash *= 16777619u; }
        var hue1 = hash % 360;
        var hue2 = (hue1 + 70) % 360;
        var top = HslToRgb(hue1, 0.65, 0.32);
        var bottom = HslToRgb(hue2, 0.70, 0.14);

        var raw = new byte[height * (1 + width * 3)];
        for (var y = 0; y < height; y++)
        {
            var t = (double)y / (height - 1);
            var r = (byte)(top.R + (bottom.R - top.R) * t);
            var g = (byte)(top.G + (bottom.G - top.G) * t);
            var b = (byte)(top.B + (bottom.B - top.B) * t);
            var row = y * (1 + width * 3);
            raw[row] = 0; // filter: none
            for (var x = 0; x < width; x++)
            {
                // soft diagonal sheen
                var sheen = Math.Max(0, 1 - Math.Abs((x + y) / (double)(width + height) - 0.35) * 4) * 28;
                var i = row + 1 + x * 3;
                raw[i] = (byte)Math.Min(255, r + sheen);
                raw[i + 1] = (byte)Math.Min(255, g + sheen);
                raw[i + 2] = (byte)Math.Min(255, b + sheen);
            }
        }

        using var output = new MemoryStream();
        output.Write([137, 80, 78, 71, 13, 10, 26, 10]);
        var ihdr = new byte[13];
        WriteInt32(ihdr, 0, width); WriteInt32(ihdr, 4, height);
        ihdr[8] = 8; ihdr[9] = 2; // 8-bit RGB
        WriteChunk(output, "IHDR", ihdr);

        using var compressed = new MemoryStream();
        using (var zlib = new ZLibStream(compressed, CompressionLevel.Optimal, leaveOpen: true))
            zlib.Write(raw);
        WriteChunk(output, "IDAT", compressed.ToArray());
        WriteChunk(output, "IEND", []);
        return output.ToArray();
    }

    private static (int R, int G, int B) HslToRgb(double h, double s, double l)
    {
        var c = (1 - Math.Abs(2 * l - 1)) * s;
        var x = c * (1 - Math.Abs(h / 60 % 2 - 1));
        var m = l - c / 2;
        var (r, g, b) = h switch
        {
            < 60 => (c, x, 0.0), < 120 => (x, c, 0.0), < 180 => (0.0, c, x),
            < 240 => (0.0, x, c), < 300 => (x, 0.0, c), _ => (c, 0.0, x)
        };
        return ((int)((r + m) * 255), (int)((g + m) * 255), (int)((b + m) * 255));
    }

    private static void WriteInt32(byte[] buffer, int offset, int value)
    {
        buffer[offset] = (byte)(value >> 24); buffer[offset + 1] = (byte)(value >> 16);
        buffer[offset + 2] = (byte)(value >> 8); buffer[offset + 3] = (byte)value;
    }

    private static void WriteChunk(Stream output, string type, byte[] data)
    {
        var header = new byte[4];
        WriteInt32(header, 0, data.Length);
        output.Write(header);
        var typeBytes = System.Text.Encoding.ASCII.GetBytes(type);
        output.Write(typeBytes);
        output.Write(data);
        var crc = Crc32(typeBytes, data);
        WriteInt32(header, 0, (int)crc);
        output.Write(header);
    }

    private static uint Crc32(byte[] type, byte[] data)
    {
        var crc = 0xFFFFFFFFu;
        foreach (var b in type.Concat(data))
        {
            crc ^= b;
            for (var k = 0; k < 8; k++)
                crc = (crc & 1) != 0 ? 0xEDB88320u ^ (crc >> 1) : crc >> 1;
        }
        return crc ^ 0xFFFFFFFFu;
    }
}
