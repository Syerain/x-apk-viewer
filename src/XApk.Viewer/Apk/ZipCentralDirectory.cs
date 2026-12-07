using System.Buffers.Binary;
using System.Text;

namespace XApkViewer.Apk;

internal sealed class ZipCentralEntry
{
    public string Name { get; init; } = string.Empty;

    public int Method { get; init; }

    public ushort DosTime { get; init; }

    public ushort DosDate { get; init; }

    public uint Crc32 { get; init; }

    public long CompressedSize { get; init; }

    public long UncompressedSize { get; init; }

    public string MethodName => Method switch
    {
        0 => "Stored",
        8 => "Deflated",
        9 => "Deflate64",
        12 => "BZIP2",
        14 => "LZMA",
        93 => "Zstandard",
        95 => "XZ",
        98 => "PPMd",
        _ => $"Method {Method}",
    };

    /// <summary>
    /// ZIP stores DOS date and time words. A zero date means the archive carries no
    /// timestamp, and values below 1980 cannot occur, so both are reported as unset.
    /// </summary>
    public DateTime? ModifiedLocal
    {
        get
        {
            if (DosDate == 0 || ((DosDate >> 9) & 0x7F) == 0)
            {
                return null;
            }

            int day = DosDate & 0x1F;
            int month = (DosDate >> 5) & 0x0F;
            int year = 1980 + ((DosDate >> 9) & 0x7F);

            int second = (DosTime & 0x1F) * 2;
            int minute = (DosTime >> 5) & 0x3F;
            int hour = (DosTime >> 11) & 0x1F;

            if (month is < 1 or > 12 || day is < 1 or > 31 || hour > 23 || minute > 59 || second > 59)
            {
                return null;
            }

            try
            {
                return new DateTime(year, month, day, hour, minute, second, DateTimeKind.Unspecified);
            }
            catch (ArgumentOutOfRangeException)
            {
                return null;
            }
        }
    }
}

/// <summary>
/// Reads the ZIP central directory directly. System.IO.Compression applies time zone
/// conversion to DOS timestamps, which makes the original values hard to report, and
/// it does not expose the compression method identifier.
/// </summary>
internal static class ZipCentralDirectory
{
    public static Dictionary<string, ZipCentralEntry> Read(Stream stream, long centralDirectoryOffset, long centralDirectorySize)
    {
        var result = new Dictionary<string, ZipCentralEntry>(StringComparer.Ordinal);
        if (centralDirectorySize <= 0 || centralDirectorySize > 256L * 1024 * 1024)
        {
            return result;
        }

        if (centralDirectoryOffset < 0 || centralDirectoryOffset + centralDirectorySize > stream.Length)
        {
            return result;
        }

        var buffer = new byte[centralDirectorySize];
        stream.Position = centralDirectoryOffset;
        ZipTail.ReadExactly(stream, buffer, 0, buffer.Length);

        int pos = 0;
        while (pos + 46 <= buffer.Length)
        {
            if (BinaryPrimitives.ReadUInt32LittleEndian(buffer.AsSpan(pos, 4)) != 0x02014b50)
            {
                break;
            }

            ushort flags = BinaryPrimitives.ReadUInt16LittleEndian(buffer.AsSpan(pos + 8, 2));
            ushort method = BinaryPrimitives.ReadUInt16LittleEndian(buffer.AsSpan(pos + 10, 2));
            ushort dosTime = BinaryPrimitives.ReadUInt16LittleEndian(buffer.AsSpan(pos + 12, 2));
            ushort dosDate = BinaryPrimitives.ReadUInt16LittleEndian(buffer.AsSpan(pos + 14, 2));
            uint crc = BinaryPrimitives.ReadUInt32LittleEndian(buffer.AsSpan(pos + 16, 4));
            uint compressedSize = BinaryPrimitives.ReadUInt32LittleEndian(buffer.AsSpan(pos + 20, 4));
            uint uncompressedSize = BinaryPrimitives.ReadUInt32LittleEndian(buffer.AsSpan(pos + 24, 4));
            ushort nameLength = BinaryPrimitives.ReadUInt16LittleEndian(buffer.AsSpan(pos + 28, 2));
            ushort extraLength = BinaryPrimitives.ReadUInt16LittleEndian(buffer.AsSpan(pos + 30, 2));
            ushort commentLength = BinaryPrimitives.ReadUInt16LittleEndian(buffer.AsSpan(pos + 32, 2));

            int nameStart = pos + 46;
            int nameEnd = nameStart + nameLength;
            if (nameEnd > buffer.Length)
            {
                break;
            }

            bool utf8 = (flags & 0x0800) != 0;
            string name = utf8
                ? Encoding.UTF8.GetString(buffer, nameStart, nameLength)
                : Encoding.Latin1.GetString(buffer, nameStart, nameLength);

            result[name] = new ZipCentralEntry
            {
                Name = name,
                Method = method,
                DosTime = dosTime,
                DosDate = dosDate,
                Crc32 = crc,
                CompressedSize = compressedSize,
                UncompressedSize = uncompressedSize,
            };

            pos = nameEnd + extraLength + commentLength;
        }

        return result;
    }
}
