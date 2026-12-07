using System.Text;
using XApkViewer.Models;

namespace XApkViewer.Apk;

internal static class DexReader
{
    private const int HeaderSize = 112;

    public static DexFileInfo? Read(Stream stream, string name, long uncompressedSize)
    {
        var header = new byte[HeaderSize];
        int read = 0;
        while (read < HeaderSize)
        {
            int chunk = stream.Read(header, read, HeaderSize - read);
            if (chunk <= 0)
            {
                break;
            }

            read += chunk;
        }

        if (read < HeaderSize)
        {
            return new DexFileInfo { Name = name, Size = uncompressedSize, Version = "?" };
        }

        if (header[0] != 'd' || header[1] != 'e' || header[2] != 'x' || header[3] != '\n')
        {
            return new DexFileInfo { Name = name, Size = uncompressedSize, Version = "?" };
        }

        string version = Encoding.ASCII.GetString(header, 4, 3);

        return new DexFileInfo
        {
            Name = name,
            Size = uncompressedSize,
            Version = version,
            StringCount = Bin.I32(header, 56),
            ClassCount = Bin.I32(header, 96),
            FieldCount = Bin.I32(header, 80),
            MethodCount = Bin.I32(header, 88),
        };
    }
}
