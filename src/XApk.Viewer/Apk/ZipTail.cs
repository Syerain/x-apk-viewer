using System.Buffers.Binary;
using System.Security.Cryptography;

namespace XApkViewer.Apk;

internal sealed class ZipTail
{
    public long EocdOffset { get; init; }

    public long EocdSize { get; init; }

    public long CentralDirectoryOffset { get; init; }

    public long CentralDirectorySize { get; init; }

    public ushort CommentLength { get; init; }

    public bool IsZip64 { get; init; }

    public static ZipTail? Locate(Stream stream, long length)
    {
        if (length < 22)
        {
            return null;
        }

        int tailLength = (int)Math.Min(length, 22 + 65535 + 64);
        var tail = new byte[tailLength];
        stream.Position = length - tailLength;
        ReadExactly(stream, tail, 0, tailLength);

        for (int i = tailLength - 22; i >= 0; i--)
        {
            if (tail[i] != 0x50 || tail[i + 1] != 0x4b || tail[i + 2] != 0x05 || tail[i + 3] != 0x06)
            {
                continue;
            }

            ushort commentLength = BinaryPrimitives.ReadUInt16LittleEndian(tail.AsSpan(i + 20, 2));
            if (i + 22 + commentLength != tailLength)
            {
                continue;
            }

            uint cdSize = BinaryPrimitives.ReadUInt32LittleEndian(tail.AsSpan(i + 12, 4));
            uint cdOffset = BinaryPrimitives.ReadUInt32LittleEndian(tail.AsSpan(i + 16, 4));
            long eocdOffset = length - tailLength + i;
            bool zip64 = cdOffset == 0xFFFFFFFF || cdSize == 0xFFFFFFFF;

            if (zip64 && TryReadZip64(stream, eocdOffset, out long zip64CdOffset, out long zip64CdSize))
            {
                return new ZipTail
                {
                    EocdOffset = eocdOffset,
                    EocdSize = 22 + commentLength,
                    CentralDirectoryOffset = zip64CdOffset,
                    CentralDirectorySize = zip64CdSize,
                    CommentLength = commentLength,
                    IsZip64 = true,
                };
            }

            if (cdOffset == 0xFFFFFFFF || cdSize == 0xFFFFFFFF)
            {
                return null;
            }

            return new ZipTail
            {
                EocdOffset = eocdOffset,
                EocdSize = 22 + commentLength,
                CentralDirectoryOffset = cdOffset,
                CentralDirectorySize = cdSize,
                CommentLength = commentLength,
                IsZip64 = false,
            };
        }

        return null;
    }

    private static bool TryReadZip64(Stream stream, long eocdOffset, out long cdOffset, out long cdSize)
    {
        cdOffset = 0;
        cdSize = 0;

        if (eocdOffset < 20)
        {
            return false;
        }

        var locator = new byte[20];
        stream.Position = eocdOffset - 20;
        ReadExactly(stream, locator, 0, locator.Length);

        if (BinaryPrimitives.ReadUInt32LittleEndian(locator) != 0x07064b50)
        {
            return false;
        }

        ulong zip64Offset = BinaryPrimitives.ReadUInt64LittleEndian(locator.AsSpan(8, 8));
        if (zip64Offset + 56 > (ulong)eocdOffset)
        {
            return false;
        }

        var zip64 = new byte[56];
        stream.Position = (long)zip64Offset;
        ReadExactly(stream, zip64, 0, zip64.Length);

        if (BinaryPrimitives.ReadUInt32LittleEndian(zip64) != 0x06064b50)
        {
            return false;
        }

        cdSize = (long)BinaryPrimitives.ReadUInt64LittleEndian(zip64.AsSpan(40, 8));
        cdOffset = (long)BinaryPrimitives.ReadUInt64LittleEndian(zip64.AsSpan(48, 8));
        return true;
    }

    internal static void ReadExactly(Stream stream, byte[] buffer, int offset, int count)
    {
        int total = 0;
        while (total < count)
        {
            int read = stream.Read(buffer, offset + total, count - total);
            if (read <= 0)
            {
                throw new EndOfStreamException("Unexpected end of file.");
            }

            total += read;
        }
    }
}

internal sealed class ApkSigningBlock
{
    public const string MagicText = "APK Sig Block 42";

    public long Offset { get; init; }

    public long Size { get; init; }

    public Dictionary<int, byte[]> Pairs { get; } = new();

    public static ApkSigningBlock? TryRead(Stream stream, long centralDirectoryOffset)
    {
        if (centralDirectoryOffset < 32)
        {
            return null;
        }

        var footer = new byte[24];
        stream.Position = centralDirectoryOffset - footer.Length;
        ZipTail.ReadExactly(stream, footer, 0, footer.Length);

        if (System.Text.Encoding.ASCII.GetString(footer, 8, 16) != MagicText)
        {
            return null;
        }

        long size = (long)BinaryPrimitives.ReadUInt64LittleEndian(footer);
        long blockOffset = centralDirectoryOffset - size - 8;
        if (size <= 24 || blockOffset < 0)
        {
            return null;
        }

        long total = size + 8;
        if (total > 64L * 1024 * 1024)
        {
            return null;
        }

        var block = new byte[total];
        stream.Position = blockOffset;
        ZipTail.ReadExactly(stream, block, 0, block.Length);

        var signingBlock = new ApkSigningBlock { Offset = blockOffset, Size = total };

        int pos = 8;
        int end = block.Length - 24;
        while (pos + 12 <= end)
        {
            ulong pairLength = BinaryPrimitives.ReadUInt64LittleEndian(block.AsSpan(pos, 8));
            if (pairLength < 4 || pairLength > (ulong)(end - pos))
            {
                break;
            }

            int id = BinaryPrimitives.ReadInt32LittleEndian(block.AsSpan(pos + 8, 4));
            int valueLength = (int)pairLength - 4;
            var value = new byte[valueLength];
            Buffer.BlockCopy(block, pos + 12, value, 0, valueLength);
            signingBlock.Pairs[id] = value;
            pos += (int)pairLength + 8;
        }

        return signingBlock;
    }
}

internal static class ApkContentDigest
{
    public const int ChunkSize = 1024 * 1024;

    /// <summary>
    /// Computes the APK Signature Scheme v2/v3 chunked content digest over the three
    /// signed sections. The End of Central Directory record is rewritten so that its
    /// central directory offset points at the signing block, matching the specification.
    /// </summary>
    public static byte[] Compute(
        Stream stream,
        long signingBlockOffset,
        long centralDirectoryOffset,
        long centralDirectorySize,
        long eocdOffset,
        int eocdSize,
        HashAlgorithmName algorithm)
    {
        var eocd = new byte[eocdSize];
        stream.Position = eocdOffset;
        ZipTail.ReadExactly(stream, eocd, 0, eocd.Length);

        if (eocd.Length >= 20)
        {
            BinaryPrimitives.WriteUInt32LittleEndian(eocd.AsSpan(16, 4), (uint)signingBlockOffset);
        }

        var sections = new List<(long Offset, long Length)>
        {
            (0, signingBlockOffset),
            (centralDirectoryOffset, centralDirectorySize),
        };

        // Each signed section is chunked independently: the final chunk of a
        // section is flushed even when it is smaller than the 1 MB chunk size.
        var hasher = new ChunkedDigest(algorithm);
        foreach ((long offset, long length) in sections)
        {
            stream.Position = offset;
            hasher.Append(stream, length, endOfSection: true);
        }

        hasher.Append(eocd, endOfSection: true);
        return hasher.Finish();
    }

    private sealed class ChunkedDigest
    {
        private readonly HashAlgorithmName _algorithm;
        private readonly IncrementalHash _chunkHasher;
        private readonly byte[] _buffer = new byte[ChunkSize];
        private readonly List<byte[]> _chunkDigests = new();
        private int _fill;

        public ChunkedDigest(HashAlgorithmName algorithm)
        {
            _algorithm = algorithm;
            _chunkHasher = IncrementalHash.CreateHash(algorithm);
        }

        public void Append(Stream stream, long length, bool endOfSection)
        {
            long remaining = length;
            while (remaining > 0)
            {
                int want = (int)Math.Min(ChunkSize - _fill, remaining);
                int read = stream.Read(_buffer, _fill, want);
                if (read <= 0)
                {
                    throw new EndOfStreamException("Unexpected end of file while hashing sections.");
                }

                _fill += read;
                remaining -= read;
                if (_fill == ChunkSize)
                {
                    FlushChunk();
                }
            }

            if (endOfSection && _fill > 0)
            {
                FlushChunk();
            }
        }

        public void Append(byte[] data, bool endOfSection)
        {
            int offset = 0;
            while (offset < data.Length)
            {
                int want = Math.Min(ChunkSize - _fill, data.Length - offset);
                Buffer.BlockCopy(data, offset, _buffer, _fill, want);
                _fill += want;
                offset += want;
                if (_fill == ChunkSize)
                {
                    FlushChunk();
                }
            }

            if (endOfSection && _fill > 0)
            {
                FlushChunk();
            }
        }

        private void FlushChunk()
        {
            Span<byte> prefix = stackalloc byte[5];
            prefix[0] = 0xa5;
            BinaryPrimitives.WriteUInt32LittleEndian(prefix[1..], (uint)_fill);
            _chunkHasher.AppendData(prefix);
            _chunkHasher.AppendData(_buffer, 0, _fill);
            _chunkDigests.Add(_chunkHasher.GetHashAndReset());
            _fill = 0;
        }

        public byte[] Finish()
        {
            if (_fill > 0)
            {
                FlushChunk();
            }

            using var final = IncrementalHash.CreateHash(_algorithm);
            Span<byte> prefix = stackalloc byte[5];
            prefix[0] = 0x5a;
            BinaryPrimitives.WriteUInt32LittleEndian(prefix[1..], (uint)_chunkDigests.Count);
            final.AppendData(prefix);

            foreach (byte[] digest in _chunkDigests)
            {
                final.AppendData(digest);
            }

            return final.GetHashAndReset();
        }
    }
}
