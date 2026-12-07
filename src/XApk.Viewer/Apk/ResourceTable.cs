using System.Text;

namespace XApkViewer.Apk;

internal sealed class ResourceValue
{
    public string Config { get; init; } = "default";

    public int Density { get; init; }

    public int SdkVersion { get; init; }

    public bool IsDefault { get; init; }

    public byte DataType { get; init; }

    public int Data { get; init; }
}

/// <summary>
/// Minimal but complete reader for the compiled resource table (resources.arsc).
/// It resolves resource identifiers down to strings, which is required to display
/// application labels and icons that are declared as resource references.
/// </summary>
internal sealed class ResourceTable
{
    private readonly Dictionary<int, List<ResourceValue>> _values = new();
    private readonly HashSet<string> _configs = new(StringComparer.Ordinal);
    private StringPool? _globalStrings;

    public int PackageCount { get; private set; }

    public int TypeCount { get; private set; }

    public int EntryCount { get; private set; }

    public int ConfigCount { get; private set; }

    public List<string> PackageNames { get; } = new();

    public static ResourceTable? TryParse(byte[] data)
    {
        if (data.Length < 12 || Bin.U16(data, 0) != ChunkType.Table)
        {
            return null;
        }

        var table = new ResourceTable();
        int headerSize = Bin.U16(data, 2);
        int tableSize = Math.Min(Bin.I32(data, 4), data.Length);
        int packageCount = Bin.I32(data, 8);

        int pos = headerSize;
        while (pos + 8 <= tableSize)
        {
            ushort type = Bin.U16(data, pos);
            int chunkHeader = Bin.U16(data, pos + 2);
            int chunkSize = Bin.I32(data, pos + 4);
            if (chunkSize < 8 || pos + chunkSize > data.Length)
            {
                break;
            }

            if (type == ChunkType.StringPool && table._globalStrings is null)
            {
                table._globalStrings = StringPool.TryParse(data, pos);
            }
            else if (type == ChunkType.TablePackage)
            {
                table.ParsePackage(data, pos, chunkHeader, chunkSize);
            }

            pos += chunkSize;
        }

        table.PackageCount = packageCount;
        return table;
    }

    private void ParsePackage(byte[] data, int offset, int headerSize, int chunkSize)
    {
        int packageId = Bin.I32(data, offset + 8);

        int nameBytes = 256;
        string packageName = Encoding.Unicode.GetString(data, offset + 12, nameBytes).TrimEnd('\0');

        int typeStringsOffset = Bin.I32(data, offset + 268);
        int keyStringsOffset = Bin.I32(data, offset + 276);

        StringPool? typeStrings = typeStringsOffset > 0 ? StringPool.TryParse(data, offset + typeStringsOffset) : null;
        StringPool? keyStrings = keyStringsOffset > 0 ? StringPool.TryParse(data, offset + keyStringsOffset) : null;

        if (!string.IsNullOrEmpty(packageName) && !PackageNames.Contains(packageName))
        {
            PackageNames.Add(packageName);
        }

        int end = offset + chunkSize;
        int pos = offset + headerSize;
        while (pos + 8 <= end)
        {
            ushort type = Bin.U16(data, pos);
            int chunkHeader = Bin.U16(data, pos + 2);
            int size = Bin.I32(data, pos + 4);
            if (size < 8 || pos + size > end)
            {
                break;
            }

            if (type == ChunkType.TableType)
            {
                ParseType(data, pos, chunkHeader, size, packageId, keyStrings);
            }

            pos += size;
        }
    }

    private void ParseType(
        byte[] data,
        int offset,
        int headerSize,
        int chunkSize,
        int packageId,
        StringPool? keyStrings)
    {
        if (offset + 24 > data.Length)
        {
            return;
        }

        int typeId = data[offset + 8];
        int flags = data[offset + 9];
        int entryCount = Bin.I32(data, offset + 12);
        int entriesStart = Bin.I32(data, offset + 16);
        int configSize = Bin.I32(data, offset + 20);

        int configOffset = offset + 20;
        string config = DescribeConfig(data, configOffset, configSize);
        int density = configSize >= 16 ? Bin.U16(data, configOffset + 14) : 0;
        int sdkVersion = configSize >= 26 ? Bin.U16(data, configOffset + 24) : 0;
        bool isDefault = config == "default";

        TypeCount++;
        if (_configs.Add(config))
        {
            ConfigCount++;
        }

        int offsetsStart = offset + headerSize;
        int entriesBase = offset + entriesStart;
        if (entryCount < 0 || entryCount > 1_000_000)
        {
            return;
        }

        var seen = new HashSet<int>();

        for (int i = 0; i < entryCount; i++)
        {
            int entryIndex;
            int entryOffset;

            if ((flags & 0x01) != 0)
            {
                // Sparse encoding: 32-bit records of (entry index << 16 | offset / 4).
                if (!Bin.Has(data, offsetsStart + i * 4, 4))
                {
                    break;
                }

                uint packed = Bin.U32(data, offsetsStart + i * 4);
                entryIndex = (int)(packed >> 16);
                entryOffset = (int)((packed & 0xFFFF) * 4);
            }
            else if ((flags & 0x02) != 0)
            {
                if (!Bin.Has(data, offsetsStart + i * 2, 2))
                {
                    break;
                }

                ushort packed16 = Bin.U16(data, offsetsStart + i * 2);
                if (packed16 == 0xFFFF)
                {
                    continue;
                }

                entryIndex = i;
                entryOffset = packed16 * 4;
            }
            else
            {
                if (!Bin.Has(data, offsetsStart + i * 4, 4))
                {
                    break;
                }

                uint raw = Bin.U32(data, offsetsStart + i * 4);
                if (raw == 0xFFFFFFFF)
                {
                    continue;
                }

                entryIndex = i;
                entryOffset = (int)raw;
            }

            if (entryIndex < 0 || entryIndex > 0xFFFF || !seen.Add(entryIndex))
            {
                continue;
            }

            int entryPos = entriesBase + entryOffset;
            if (!Bin.Has(data, entryPos, 8))
            {
                continue;
            }

            int entrySize = Bin.U16(data, entryPos);
            int entryFlags = Bin.U16(data, entryPos + 2);

            if ((entryFlags & 0x0008) != 0)
            {
                // Compact entries encode the value inline; not needed for string lookups.
                continue;
            }

            if ((entryFlags & 0x0001) != 0)
            {
                // Complex (bag) entry.
                continue;
            }

            int valuePos = entryPos + entrySize;
            if (!Bin.Has(data, valuePos, 8))
            {
                continue;
            }

            byte dataType = data[valuePos + 3];
            int valueData = Bin.I32(data, valuePos + 4);

            int resourceId = (packageId << 24) | (typeId << 16) | entryIndex;
            EntryCount++;

            if (!_values.TryGetValue(resourceId, out List<ResourceValue>? list))
            {
                list = new List<ResourceValue>();
                _values[resourceId] = list;
            }

            list.Add(new ResourceValue
            {
                Config = config,
                Density = density,
                SdkVersion = sdkVersion,
                IsDefault = isDefault,
                DataType = dataType,
                Data = valueData,
            });
        }
    }

    private static string DescribeConfig(byte[] data, int offset, int size)
    {
        if (size < 28 || offset + 28 > data.Length)
        {
            return "default";
        }

        var parts = new List<string>();

        char lang0 = (char)data[offset + 8];
        char lang1 = (char)data[offset + 9];
        if (lang0 != 0 && lang1 != 0)
        {
            string language = new string(new[] { lang0, lang1 });
            string region = string.Empty;
            char c0 = (char)data[offset + 10];
            char c1 = (char)data[offset + 11];
            if (c0 != 0 && c1 != 0)
            {
                region = new string(new[] { c0, c1 });
            }

            parts.Add(region.Length > 0 ? $"{language}-r{region}" : language);
        }

        int density = Bin.U16(data, offset + 14);
        if (density != 0)
        {
            parts.Add($"dpi{density}");
        }

        int sdk = Bin.U16(data, offset + 24);
        if (sdk != 0)
        {
            parts.Add($"v{sdk}");
        }

        return parts.Count == 0 ? "default" : string.Join("-", parts);
    }

    public IReadOnlyList<(string Config, string Value)> GetStringVariants(int resourceId)
    {
        var result = new List<(string, string)>();
        if (!_values.TryGetValue(resourceId, out List<ResourceValue>? values))
        {
            return result;
        }

        foreach (ResourceValue value in values)
        {
            string? text = ToString(value, 0);
            if (text is not null)
            {
                result.Add((value.Config, text));
            }
        }

        return result;
    }

    public string? ResolveString(int resourceId) => Resolve(resourceId, 0, out _);

    private string? Resolve(int resourceId, int depth, out ResourceValue? resolvedValue)
    {
        resolvedValue = null;
        if (depth > 8 || !_values.TryGetValue(resourceId, out List<ResourceValue>? values) || values.Count == 0)
        {
            return null;
        }

        ResourceValue? chosen = values.FirstOrDefault(v => v.IsDefault) ?? values[0];
        resolvedValue = chosen;
        return ToString(chosen, depth);
    }

    private string? ToString(ResourceValue value, int depth)
    {
        switch (value.DataType)
        {
            case ResValueType.String:
                return _globalStrings?.Get(value.Data);

            case ResValueType.Reference:
            case ResValueType.DynamicReference:
                return Resolve(value.Data, depth + 1, out _);

            case ResValueType.IntDec:
                return value.Data.ToString();

            case ResValueType.IntHex:
                return $"0x{value.Data:x8}";

            case ResValueType.IntBoolean:
                return value.Data != 0 ? "true" : "false";

            default:
                return null;
        }
    }

    /// <summary>
    /// Returns the highest density raster path for a resource identifier, which is
    /// the most useful variant when extracting an application icon.
    /// </summary>
    public string? ResolveBestRasterPath(int resourceId)
    {
        if (!_values.TryGetValue(resourceId, out List<ResourceValue>? values))
        {
            return null;
        }

        string? best = null;
        int bestScore = int.MinValue;

        foreach (ResourceValue value in values)
        {
            string? text = ToString(value, 0);
            if (string.IsNullOrEmpty(text))
            {
                continue;
            }

            if (!text.EndsWith(".png", StringComparison.OrdinalIgnoreCase)
                && !text.EndsWith(".jpg", StringComparison.OrdinalIgnoreCase)
                && !text.EndsWith(".jpeg", StringComparison.OrdinalIgnoreCase)
                && !text.EndsWith(".webp", StringComparison.OrdinalIgnoreCase))
            {
                continue;
            }

            int score = value.Density;
            if (text.Contains("anydpi", StringComparison.OrdinalIgnoreCase))
            {
                score -= 1000;
            }

            if (score > bestScore)
            {
                bestScore = score;
                best = text;
            }
        }

        return best;
    }
}
