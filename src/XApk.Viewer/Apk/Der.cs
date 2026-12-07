using System.Text;

namespace XApkViewer.Apk;

/// <summary>Minimal DER (ASN.1) element reader used for PKCS#7 structures.</summary>
internal readonly struct DerElement
{
    private DerElement(byte tag, int start, int headerLength, int contentStart, int contentEnd)
    {
        Tag = tag;
        Start = start;
        HeaderLength = headerLength;
        ContentStart = contentStart;
        ContentEnd = contentEnd;
    }

    public byte Tag { get; }

    public int Start { get; }

    public int HeaderLength { get; }

    public int ContentStart { get; }

    public int ContentEnd { get; }

    public int End => ContentEnd;

    public int ContentLength => ContentEnd - ContentStart;

    public bool IsConstructed => (Tag & 0x20) != 0;

    public static DerElement Read(byte[] data, int offset)
    {
        if (offset < 0 || offset + 2 > data.Length)
        {
            throw new InvalidDataException("Truncated DER element.");
        }

        byte tag = data[offset];
        int pos = offset + 1;
        int firstLength = data[pos++];
        int length;

        if (firstLength < 0x80)
        {
            length = firstLength;
        }
        else
        {
            int lengthBytes = firstLength & 0x7F;
            if (lengthBytes is 0 or > 4 || pos + lengthBytes > data.Length)
            {
                throw new InvalidDataException("Unsupported DER length encoding.");
            }

            length = 0;
            for (int i = 0; i < lengthBytes; i++)
            {
                length = (length << 8) | data[pos++];
            }
        }

        int contentStart = pos;
        int contentEnd = contentStart + length;
        if (contentEnd < contentStart || contentEnd > data.Length)
        {
            throw new InvalidDataException("DER element exceeds the buffer.");
        }

        return new DerElement(tag, offset, contentStart - offset, contentStart, contentEnd);
    }

    public List<DerElement> Children(byte[] data)
    {
        var result = new List<DerElement>();
        int pos = ContentStart;
        while (pos < ContentEnd)
        {
            DerElement child = Read(data, pos);
            if (child.End <= pos)
            {
                throw new InvalidDataException("malformed DER nesting");
            }

            result.Add(child);
            pos = child.End;
        }

        return result;
    }

    public byte[] Content(byte[] data)
    {
        var value = new byte[ContentLength];
        Buffer.BlockCopy(data, ContentStart, value, 0, ContentLength);
        return value;
    }

    public byte[] WholeElement(byte[] data)
    {
        var value = new byte[End - Start];
        Buffer.BlockCopy(data, Start, value, 0, value.Length);
        return value;
    }

    public string ReadOid(byte[] data)
    {
        if (Tag != 0x06 || ContentLength == 0)
        {
            return string.Empty;
        }

        var parts = new List<int>();
        int first = data[ContentStart];
        parts.Add(first / 40);
        parts.Add(first % 40);

        int value = 0;
        for (int i = ContentStart + 1; i < ContentEnd; i++)
        {
            value = (value << 7) | (data[i] & 0x7F);
            if ((data[i] & 0x80) == 0)
            {
                parts.Add(value);
                value = 0;
            }
        }

        var sb = new StringBuilder();
        for (int i = 0; i < parts.Count; i++)
        {
            if (i > 0)
            {
                sb.Append('.');
            }

            sb.Append(parts[i]);
        }

        return sb.ToString();
    }
}
