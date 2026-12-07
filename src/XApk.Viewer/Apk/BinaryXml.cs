using System.Text;

namespace XApkViewer.Apk;

internal static class Bin
{
    public static ushort U16(byte[] b, int o) => (ushort)(b[o] | (b[o + 1] << 8));

    public static short I16(byte[] b, int o) => (short)U16(b, o);

    public static int I32(byte[] b, int o) => b[o] | (b[o + 1] << 8) | (b[o + 2] << 16) | (b[o + 3] << 24);

    public static uint U32(byte[] b, int o) => (uint)I32(b, o);

    public static long I64(byte[] b, int o) => (uint)I32(b, o) | ((long)(uint)I32(b, o + 4) << 32);

    public static bool Has(byte[] b, int o, int len) => o >= 0 && len >= 0 && o + len <= b.Length;
}

/// <summary>
/// ResStringPool parser shared by binary XML and resources.arsc.
/// </summary>
internal sealed class StringPool
{
    private readonly byte[] _data;
    private readonly int[] _offsets;
    private readonly int _stringsStart;
    private readonly bool _utf8;

    private StringPool(byte[] data, int[] offsets, int stringsStart, bool utf8, int stringCount)
    {
        _data = data;
        _offsets = offsets;
        _stringsStart = stringsStart;
        _utf8 = utf8;
        Count = stringCount;
    }

    public int Count { get; }

    public static StringPool? TryParse(byte[] buffer, int chunkOffset)
    {
        if (!Bin.Has(buffer, chunkOffset, 28) || Bin.U16(buffer, chunkOffset) != ChunkType.StringPool)
        {
            return null;
        }

        int headerSize = Bin.U16(buffer, chunkOffset + 2);
        int chunkSize = Bin.I32(buffer, chunkOffset + 4);
        int stringCount = Bin.I32(buffer, chunkOffset + 8);
        int styleCount = Bin.I32(buffer, chunkOffset + 12);
        int flags = Bin.I32(buffer, chunkOffset + 16);
        int stringsStart = Bin.I32(buffer, chunkOffset + 20);

        if (chunkSize <= 0 || stringCount < 0 || chunkSize > buffer.Length - chunkOffset)
        {
            return null;
        }

        var data = new byte[chunkSize];
        Buffer.BlockCopy(buffer, chunkOffset, data, 0, chunkSize);

        int offsetsStart = headerSize;
        if (!Bin.Has(data, offsetsStart, (stringCount + styleCount) * 4))
        {
            return null;
        }

        var offsets = new int[stringCount];
        for (int i = 0; i < stringCount; i++)
        {
            offsets[i] = Bin.I32(data, offsetsStart + i * 4);
        }

        bool utf8 = (flags & 0x100) != 0;
        return new StringPool(data, offsets, stringsStart, utf8, stringCount);
    }

    public string Get(int index)
    {
        if (index < 0 || index >= _offsets.Length)
        {
            return string.Empty;
        }

        int pos = _stringsStart + _offsets[index];
        if (pos < 0 || pos >= _data.Length)
        {
            return string.Empty;
        }

        try
        {
            if (_utf8)
            {
                ReadLength8(ref pos); // character count, unused
                int byteLength = ReadLength8(ref pos);
                if (byteLength <= 0 || pos + byteLength > _data.Length)
                {
                    return string.Empty;
                }

                return Encoding.UTF8.GetString(_data, pos, byteLength);
            }

            int charLength = ReadLength16(ref pos);
            if (charLength <= 0 || pos + charLength * 2 > _data.Length)
            {
                return string.Empty;
            }

            return Encoding.Unicode.GetString(_data, pos, charLength * 2);
        }
        catch (ArgumentOutOfRangeException)
        {
            return string.Empty;
        }
    }

    private int ReadLength8(ref int pos)
    {
        int value = _data[pos++];
        if ((value & 0x80) != 0 && pos < _data.Length)
        {
            value = ((value & 0x7F) << 8) | _data[pos++];
        }

        return value;
    }

    private int ReadLength16(ref int pos)
    {
        int value = Bin.U16(_data, pos);
        pos += 2;
        if ((value & 0x8000) != 0 && pos + 1 < _data.Length)
        {
            value = ((value & 0x7FFF) << 16) | Bin.U16(_data, pos);
            pos += 2;
        }

        return value;
    }
}

internal static class ChunkType
{
    public const ushort Null = 0x0000;
    public const ushort StringPool = 0x0001;
    public const ushort Table = 0x0002;
    public const ushort Xml = 0x0003;
    public const ushort XmlStartNamespace = 0x0100;
    public const ushort XmlEndNamespace = 0x0101;
    public const ushort XmlStartElement = 0x0102;
    public const ushort XmlEndElement = 0x0103;
    public const ushort XmlCData = 0x0104;
    public const ushort XmlResourceMap = 0x0180;
    public const ushort TablePackage = 0x0200;
    public const ushort TableType = 0x0201;
    public const ushort TableTypeSpec = 0x0202;
}

internal static class ResValueType
{
    public const byte Null = 0x00;
    public const byte Reference = 0x01;
    public const byte Attribute = 0x02;
    public const byte String = 0x03;
    public const byte Float = 0x04;
    public const byte Dimension = 0x05;
    public const byte Fraction = 0x06;
    public const byte DynamicReference = 0x07;
    public const byte DynamicAttribute = 0x08;
    public const byte IntDec = 0x10;
    public const byte IntHex = 0x11;
    public const byte IntBoolean = 0x12;
    public const byte IntColorArgb8 = 0x1c;
    public const byte IntColorRgb8 = 0x1d;
    public const byte IntColorArgb4 = 0x1e;
    public const byte IntColorRgb4 = 0x1f;
}

public sealed class AxmlAttribute
{
    public string Namespace { get; init; } = string.Empty;

    public string Name { get; init; } = string.Empty;

    public int ResourceId { get; init; }

    public string? RawValue { get; init; }

    public byte ValueType { get; init; }

    public int Data { get; init; }

    public string? StringValue { get; init; }

    public string DisplayValue => ValueType switch
    {
        ResValueType.String => StringValue ?? RawValue ?? string.Empty,
        ResValueType.Reference => $"@0x{Data:x8}",
        ResValueType.Attribute => $"?0x{Data:x8}",
        ResValueType.IntDec => Data.ToString(),
        ResValueType.IntHex => $"0x{Data:x8}",
        ResValueType.IntBoolean => Data != 0 ? "true" : "false",
        ResValueType.Float => BitConverter.Int32BitsToSingle(Data).ToString("0.###"),
        ResValueType.IntColorArgb8 => $"#{Data:x8}",
        ResValueType.IntColorRgb8 => $"#{Data & 0xFFFFFF:x6}",
        ResValueType.IntColorArgb4 => $"#{Data & 0xFFFF:x4}",
        ResValueType.IntColorRgb4 => $"#{Data & 0xFFF:x3}",
        ResValueType.Null => RawValue ?? string.Empty,
        _ => StringValue ?? RawValue ?? Data.ToString(),
    };
}

public sealed class AxmlNode
{
    private readonly List<AxmlAttribute> _attributes = new();
    private readonly List<AxmlNode> _children = new();

    public AxmlNode(string name, string namespaceUri = "")
    {
        Name = name;
        NamespaceUri = namespaceUri;
    }

    public string Name { get; }

    public string NamespaceUri { get; set; }

    public string? Text { get; set; }

    public IReadOnlyList<AxmlAttribute> Attributes => _attributes;

    public IReadOnlyList<AxmlNode> Children => _children;

    public void AddAttribute(AxmlAttribute attribute) => _attributes.Add(attribute);

    public void AddChild(AxmlNode child) => _children.Add(child);

    public AxmlAttribute? FindAttribute(string name) =>
        _attributes.FirstOrDefault(a => string.Equals(a.Name, name, StringComparison.Ordinal))
        ?? _attributes.FirstOrDefault(a => string.Equals(a.Name, name, StringComparison.OrdinalIgnoreCase));

    public string? Attr(string name) => FindAttribute(name)?.DisplayValue;

    public IEnumerable<AxmlNode> Elements(string name) =>
        _children.Where(c => string.Equals(c.Name, name, StringComparison.Ordinal));

    public IEnumerable<AxmlNode> Descendants(string name)
    {
        foreach (AxmlNode child in _children)
        {
            if (string.Equals(child.Name, name, StringComparison.Ordinal))
            {
                yield return child;
            }

            foreach (AxmlNode nested in child.Descendants(name))
            {
                yield return nested;
            }
        }
    }
}

public sealed class AxmlDocument
{
    public AxmlNode? Root { get; set; }

    public string ToXml()
    {
        var sb = new StringBuilder();
        sb.AppendLine("<?xml version=\"1.0\" encoding=\"utf-8\"?>");
        if (Root is not null)
        {
            WriteNode(sb, Root, 0);
        }

        return sb.ToString();
    }

    private static void WriteNode(StringBuilder sb, AxmlNode node, int depth)
    {
        string indent = new(' ', depth * 2);
        sb.Append(indent).Append('<').Append(node.Name);

        foreach (AxmlAttribute attribute in node.Attributes)
        {
            string prefix = attribute.Namespace.EndsWith("android", StringComparison.Ordinal) ? "android:" : string.Empty;
            sb.Append(' ').Append(prefix).Append(attribute.Name).Append("=\"")
              .Append(Escape(attribute.DisplayValue)).Append('"');
        }

        if (node.Children.Count == 0 && string.IsNullOrEmpty(node.Text))
        {
            sb.AppendLine(" />");
            return;
        }

        sb.AppendLine(">");
        if (!string.IsNullOrEmpty(node.Text))
        {
            sb.Append(indent).Append("  ").AppendLine(Escape(node.Text));
        }

        foreach (AxmlNode child in node.Children)
        {
            WriteNode(sb, child, depth + 1);
        }

        sb.Append(indent).Append("</").Append(node.Name).AppendLine(">");
    }

    private static string Escape(string value) => value
        .Replace("&", "&amp;", StringComparison.Ordinal)
        .Replace("<", "&lt;", StringComparison.Ordinal)
        .Replace(">", "&gt;", StringComparison.Ordinal)
        .Replace("\"", "&quot;", StringComparison.Ordinal);
}

/// <summary>
/// Parser for the Android binary XML (AXML) format used by AndroidManifest.xml.
/// </summary>
internal static class AxmlParser
{
    private const string AndroidNamespace = "http://schemas.android.com/apk/res/android";

    public static AxmlDocument Parse(byte[] buffer)
    {
        var document = new AxmlDocument();
        if (!Bin.Has(buffer, 0, 8) || Bin.U16(buffer, 0) != ChunkType.Xml)
        {
            throw new InvalidDataException("Not an Android binary XML document.");
        }

        int fileSize = Math.Min(Bin.I32(buffer, 4), buffer.Length);
        int pos = Bin.U16(buffer, 2);
        StringPool? pool = null;
        int[]? resourceMap = null;
        AxmlNode? current = null;
        var stack = new Stack<AxmlNode>();

        while (pos + 8 <= fileSize)
        {
            ushort type = Bin.U16(buffer, pos);
            int headerSize = Bin.U16(buffer, pos + 2);
            int chunkSize = Bin.I32(buffer, pos + 4);

            if (chunkSize < 8 || headerSize < 8 || pos + chunkSize > buffer.Length)
            {
                break;
            }

            switch (type)
            {
                case ChunkType.StringPool:
                    pool ??= StringPool.TryParse(buffer, pos);
                    break;

                case ChunkType.XmlResourceMap:
                {
                    int count = (chunkSize - headerSize) / 4;
                    resourceMap = new int[Math.Max(0, count)];
                    for (int i = 0; i < count; i++)
                    {
                        resourceMap[i] = Bin.I32(buffer, pos + headerSize + i * 4);
                    }

                    break;
                }

                case ChunkType.XmlStartElement:
                {
                    // ResXMLTree_node (type/header/size/line/comment) followed by
                    // ResXMLTree_attrExt (namespace, name, attributeStart, attributeSize,
                    // attributeCount, id/class/style indexes).
                    int ext = pos + headerSize;
                    if (!Bin.Has(buffer, ext, 20) || ext + 20 > pos + chunkSize)
                    {
                        break;
                    }

                    int nameIndex = Bin.I32(buffer, ext + 4);
                    int attrStart = Bin.U16(buffer, ext + 8);
                    int attrSize = Bin.U16(buffer, ext + 10);
                    int attrCount = Bin.U16(buffer, ext + 12);

                    if (attrSize < 20)
                    {
                        attrSize = 20;
                    }

                    string name = ResolveString(pool, nameIndex);
                    var node = new AxmlNode(name);

                    int attrPos = ext + attrStart;
                    for (int i = 0; i < attrCount; i++)
                    {
                        int ap = attrPos + i * attrSize;
                        if (ap + 20 > pos + chunkSize || ap + 20 > buffer.Length)
                        {
                            break;
                        }

                        int nsIndex = Bin.I32(buffer, ap);
                        int attrNameIndex = Bin.I32(buffer, ap + 4);
                        int rawIndex = Bin.I32(buffer, ap + 8);
                        byte valueType = buffer[ap + 15];
                        int data = Bin.I32(buffer, ap + 16);

                        string ns = ResolveString(pool, nsIndex);
                        string rawName = ResolveString(pool, attrNameIndex);
                        int resId = resourceMap is not null && attrNameIndex >= 0 && attrNameIndex < resourceMap.Length
                            ? resourceMap[attrNameIndex]
                            : 0;

                        string canonical = AndroidAttributes.Resolve(resId, rawName);

                        node.AddAttribute(new AxmlAttribute
                        {
                            Namespace = ns,
                            Name = canonical,
                            ResourceId = resId,
                            RawValue = rawIndex >= 0 ? ResolveString(pool, rawIndex) : null,
                            ValueType = valueType,
                            Data = data,
                            StringValue = valueType == ResValueType.String ? ResolveString(pool, data) : null,
                        });
                    }

                    if (current is not null)
                    {
                        current.AddChild(node);
                    }
                    else
                    {
                        document.Root = node;
                    }

                    stack.Push(node);
                    current = node;
                    break;
                }

                case ChunkType.XmlEndElement:
                    if (stack.Count > 0)
                    {
                        stack.Pop();
                        current = stack.Count > 0 ? stack.Peek() : null;
                    }

                    break;

                case ChunkType.XmlCData:
                case ChunkType.XmlStartNamespace:
                case ChunkType.XmlEndNamespace:
                default:
                    break;
            }

            pos += chunkSize;
        }

        return document;
    }

    private static string ResolveString(StringPool? pool, int index) =>
        pool is null || index < 0 ? string.Empty : pool.Get(index);
}

/// <summary>
/// Maps framework attribute resource identifiers to canonical names, so manifests
/// with stripped or obfuscated string pools still decode correctly.
/// </summary>
internal static class AndroidAttributes
{
    private static readonly Dictionary<int, string> Names = new()
    {
        [0x01010000] = "theme",
        [0x01010001] = "label",
        [0x01010002] = "icon",
        [0x01010003] = "name",
        [0x01010004] = "manageSpaceActivity",
        [0x01010005] = "allowClearUserData",
        [0x01010006] = "permission",
        [0x01010007] = "readPermission",
        [0x01010008] = "writePermission",
        [0x01010009] = "protectionLevel",
        [0x0101000a] = "permissionGroup",
        [0x0101000b] = "sharedUserId",
        [0x0101000c] = "hasCode",
        [0x0101000d] = "persistent",
        [0x0101000e] = "enabled",
        [0x0101000f] = "debuggable",
        [0x01010010] = "exported",
        [0x01010011] = "process",
        [0x01010012] = "taskAffinity",
        [0x01010013] = "multiprocess",
        [0x01010014] = "finishOnTaskLaunch",
        [0x01010015] = "clearTaskOnLaunch",
        [0x01010016] = "stateNotNeeded",
        [0x01010017] = "excludeFromRecents",
        [0x01010018] = "authorities",
        [0x01010019] = "syncable",
        [0x0101001a] = "initOrder",
        [0x0101001b] = "grantUriPermissions",
        [0x0101001c] = "priority",
        [0x0101001d] = "launchMode",
        [0x0101001e] = "screenOrientation",
        [0x0101001f] = "configChanges",
        [0x01010020] = "description",
        [0x01010021] = "targetPackage",
        [0x01010022] = "handleProfiling",
        [0x01010023] = "functionalTest",
        [0x01010024] = "value",
        [0x01010025] = "resource",
        [0x01010026] = "mimeType",
        [0x01010027] = "scheme",
        [0x01010028] = "host",
        [0x01010029] = "port",
        [0x0101002a] = "path",
        [0x0101002b] = "pathPrefix",
        [0x0101002c] = "pathPattern",
        [0x0101002d] = "action",
        [0x0101002e] = "data",
        [0x0101002f] = "targetClass",
        [0x0101020c] = "minSdkVersion",
        [0x0101021b] = "versionCode",
        [0x0101021c] = "versionName",
        [0x0101021d] = "sharedUserLabel",
        [0x01010270] = "targetSdkVersion",
        [0x01010271] = "maxSdkVersion",
        [0x01010280] = "allowBackup",
        [0x01010281] = "glEsVersion",
        [0x0101028e] = "required",
        [0x010103af] = "supportsRtl",
        [0x010103e8] = "installLocation",
        [0x010104ea] = "extractNativeLibs",
        [0x01010572] = "compileSdkVersion",
        [0x01010573] = "compileSdkVersionCodename",
        [0x01010576] = "versionCodeMajor",
    };

    public static string Resolve(int resourceId, string fallback)
    {
        // The string pool normally carries the real attribute name. The resource
        // identifier map is only needed when a tool has stripped those strings.
        if (!string.IsNullOrEmpty(fallback) && !fallback.StartsWith("attr_", StringComparison.Ordinal))
        {
            return fallback;
        }

        if (resourceId != 0 && Names.TryGetValue(resourceId, out string? name))
        {
            return name;
        }

        return string.IsNullOrEmpty(fallback) ? $"attr_0x{resourceId:x8}" : fallback;
    }
}
