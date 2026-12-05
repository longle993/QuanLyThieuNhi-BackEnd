using System.Buffers.Binary;
using System.IO.Compression;
using QuanLyThieuNhi.Application.Commands.Android;
using QuanLyThieuNhi.Domain.Enums;

namespace QuanLyThieuNhi.Services;

public sealed class CheckInAvatarStore(IWebHostEnvironment environment, IConfiguration configuration)
{
    public const int ImageLimit = 2_000_000;
    public const int RequestLimit = ImageLimit + 16_384;

    public async Task<byte[]> ReadAsync(QrPersonKind kind, Guid personId, CancellationToken ct)
    {
        try
        {
            await using var stream = File.OpenRead(PathFor(kind, personId));
            if (stream.Length > ImageLimit) throw InvalidImage();
            var image = new byte[checked((int)stream.Length)];
            await stream.ReadExactlyAsync(image, ct);
            return image;
        }
        catch (Exception error) when (error is FileNotFoundException or DirectoryNotFoundException)
        {
            throw new AndroidFailure(404, "AVATAR_NOT_FOUND", "Hồ sơ chưa có ảnh.");
        }
    }

    public async Task SaveAsync(QrPersonKind kind, Guid personId, byte[] image, CancellationToken ct)
    {
        var verified = AvatarPng.Canonicalize(image);
        var path = PathFor(kind, personId);
        var directory = Path.GetDirectoryName(path)!;
        Directory.CreateDirectory(directory);
        var pending = Path.Combine(directory, Guid.NewGuid().ToString("N") + ".tmp");
        try
        {
            await File.WriteAllBytesAsync(pending, verified, ct);
            ct.ThrowIfCancellationRequested();
            File.Move(pending, path, overwrite: true);
        }
        finally
        {
            File.Delete(pending);
        }
    }

    public void Delete(QrPersonKind kind, Guid personId)
    {
        try { File.Delete(PathFor(kind, personId)); }
        catch (DirectoryNotFoundException) { }
    }

    private string PathFor(QrPersonKind kind, Guid id)
    {
        var configured = configuration["CheckInAvatars:Directory"] ?? Path.Combine(".local", "checkin-avatars");
        var root = Path.GetFullPath(configured, environment.ContentRootPath);
        var webRoot = Path.GetFullPath(environment.WebRootPath ?? "wwwroot", environment.ContentRootPath);
        var relative = Path.GetRelativePath(webRoot, root);
        if (!Path.IsPathRooted(relative) && relative != ".." &&
            !relative.StartsWith(".." + Path.DirectorySeparatorChar, StringComparison.Ordinal))
            throw new InvalidOperationException("Avatar storage must be outside the public web root.");

        return Path.Combine(root, kind.ToString(), id.ToString("N") + ".png");
    }

    internal static AndroidFailure InvalidImage() =>
        new(400, "AVATAR_INVALID", "Ảnh PNG không hợp lệ. Chọn ảnh tối đa 2 MB và 2.048 pixel mỗi chiều.");
}

internal static class AvatarPng
{
    private static ReadOnlySpan<byte> Signature => [137, 80, 78, 71, 13, 10, 26, 10];

    internal static byte[] Canonicalize(byte[] image)
    {
        try
        {
            if (image.Length > CheckInAvatarStore.ImageLimit || !image.AsSpan().StartsWith(Signature))
                throw new InvalidDataException();

            var header = ReadOnlySpan<byte>.Empty;
            var width = 0;
            var height = 0;
            var channels = 0;
            var ended = false;
            var offset = Signature.Length;
            using var compressed = new MemoryStream();
            while (offset + 12 <= image.Length)
            {
                var length = BinaryPrimitives.ReadInt32BigEndian(image.AsSpan(offset));
                if (length < 0 || length > image.Length - offset - 12)
                    throw new InvalidDataException();

                var chunk = image.AsSpan(offset + 4, length + 4);
                var type = chunk[..4];
                var data = chunk[4..];
                if (Crc32(chunk) != BinaryPrimitives.ReadUInt32BigEndian(image.AsSpan(offset + length + 8)))
                    throw new InvalidDataException();
                if (type.SequenceEqual("IHDR"u8))
                {
                    if (offset != Signature.Length || length != 13)
                        throw new InvalidDataException();
                    width = BinaryPrimitives.ReadInt32BigEndian(data);
                    height = BinaryPrimitives.ReadInt32BigEndian(data[4..]);
                    channels = data[9] switch { 2 => 3, 6 => 4, _ => 0 };
                    if (width is < 1 or > 2048 || height is < 1 or > 2048 || channels == 0 ||
                        data[8] != 8 || data[10] != 0 || data[11] != 0 || data[12] != 0)
                        throw new InvalidDataException();
                    header = data;
                }
                else if (header.IsEmpty)
                    throw new InvalidDataException();
                else if (type.SequenceEqual("IDAT"u8))
                    compressed.Write(data);
                else if (type.SequenceEqual("IEND"u8))
                {
                    if (length != 0 || offset + 12 != image.Length)
                        throw new InvalidDataException();
                    ended = true;
                    break;
                }
                else if ((type[0] & 32) == 0)
                    throw new InvalidDataException();

                offset += length + 12;
            }
            if (!ended || compressed.Length == 0)
                throw new InvalidDataException();

            compressed.Position = 0;
            using var input = new ZLibStream(compressed, CompressionMode.Decompress);
            using var canonical = new MemoryStream();
            using (var output = new ZLibStream(canonical, CompressionLevel.Optimal, leaveOpen: true))
            {
                var row = new byte[width * channels + 1];
                for (var line = 0; line < height; line++)
                {
                    input.ReadExactly(row);
                    if (row[0] > 4) throw new InvalidDataException();
                    output.Write(row);
                }
                if (input.ReadByte() != -1) throw new InvalidDataException();
            }

            if (canonical.Length + 57 > CheckInAvatarStore.ImageLimit)
                throw new InvalidDataException();
            using var png = new MemoryStream();
            png.Write(Signature);
            WriteChunk(png, "IHDR"u8, header);
            WriteChunk(png, "IDAT"u8, canonical.GetBuffer().AsSpan(0, checked((int)canonical.Length)));
            WriteChunk(png, "IEND"u8, []);
            return png.ToArray();
        }
        catch (Exception error) when (error is InvalidDataException or EndOfStreamException)
        {
            throw CheckInAvatarStore.InvalidImage();
        }
    }

    private static void WriteChunk(Stream png, ReadOnlySpan<byte> type, ReadOnlySpan<byte> data)
    {
        Span<byte> value = stackalloc byte[4];
        BinaryPrimitives.WriteInt32BigEndian(value, data.Length);
        png.Write(value);
        var chunk = new byte[data.Length + 4];
        type.CopyTo(chunk);
        data.CopyTo(chunk.AsSpan(4));
        png.Write(chunk);
        BinaryPrimitives.WriteUInt32BigEndian(value, Crc32(chunk));
        png.Write(value);
    }

    private static uint Crc32(ReadOnlySpan<byte> content)
    {
        var crc = uint.MaxValue;
        foreach (var value in content)
        {
            crc ^= value;
            for (var index = 0; index < 8; index++)
                crc = (crc & 1) != 0 ? (crc >> 1) ^ 0xedb88320 : crc >> 1;
        }
        return ~crc;
    }
}
