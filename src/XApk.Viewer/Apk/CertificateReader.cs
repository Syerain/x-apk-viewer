using System.Security.Cryptography;
using System.Security.Cryptography.X509Certificates;
using System.Text;
using XApkViewer.Models;

namespace XApkViewer.Apk;

internal static class CertificateReader
{
    public static X509Certificate2? FromDer(byte[] der)
    {
        try
        {
            return new X509Certificate2(der);
        }
        catch (CryptographicException)
        {
            return null;
        }
    }

    /// <summary>
    /// Extracts every certificate from a PKCS#7 SignedData blob (the JAR signature
    /// block in META-INF). Uses the platform importer first and falls back to a
    /// minimal DER walk so unusual encodings still yield certificates.
    /// </summary>
    public static List<X509Certificate2> FromPkcs7(byte[] pkcs7)
    {
        var result = new List<X509Certificate2>();

        try
        {
            var collection = new X509Certificate2Collection();
            collection.Import(pkcs7);
            result.AddRange(collection.Cast<X509Certificate2>());
        }
        catch (CryptographicException)
        {
            // Fall through to the DER walk below.
        }

        if (result.Count > 0)
        {
            return result;
        }

        try
        {
            foreach (byte[] certDer in FindCertificates(pkcs7))
            {
                X509Certificate2? cert = FromDer(certDer);
                if (cert is not null)
                {
                    result.Add(cert);
                }
            }
        }
        catch (Exception ex) when (ex is ArgumentOutOfRangeException or IndexOutOfRangeException or InvalidDataException)
        {
            // Malformed PKCS#7: return whatever was found.
        }

        return result;
    }

    private static IEnumerable<byte[]> FindCertificates(byte[] der)
    {
        DerCursor outer = DerCursor.Read(der, 0);
        if (outer.Tag != 0x30)
        {
            yield break;
        }

        // ContentInfo ::= SEQUENCE { contentType OID, content [0] EXPLICIT ANY }
        DerCursor? explicitContent = null;
        int pos = outer.ContentStart;
        int end = outer.ContentEnd;
        while (pos < end)
        {
            DerCursor child = DerCursor.Read(der, pos);
            if (child.Tag == 0xA0)
            {
                explicitContent = child;
                break;
            }

            pos = child.End;
        }

        if (explicitContent is null)
        {
            yield break;
        }

        DerCursor signedData = DerCursor.Read(der, explicitContent.Value.ContentStart);
        if (signedData.Tag != 0x30)
        {
            yield break;
        }

        // SignedData ::= SEQUENCE { version, digestAlgorithms, contentInfo, certificates [0] IMPLICIT, ... }
        pos = signedData.ContentStart;
        end = signedData.ContentEnd;
        while (pos < end)
        {
            DerCursor child = DerCursor.Read(der, pos);
            if (child.Tag == 0xA0)
            {
                int inner = child.ContentStart;
                while (inner < child.ContentEnd)
                {
                    DerCursor cert = DerCursor.Read(der, inner);
                    if (cert.Tag != 0x30)
                    {
                        break;
                    }

                    var bytes = new byte[cert.End - cert.Start];
                    Buffer.BlockCopy(der, cert.Start, bytes, 0, bytes.Length);
                    yield return bytes;
                    inner = cert.End;
                }

                yield break;
            }

            pos = child.End;
        }
    }

    public static CertificateInfo Describe(X509Certificate2 certificate, string scheme)
    {
        string subject = certificate.Subject;
        string issuer = certificate.Issuer;

        return new CertificateInfo
        {
            Subject = subject,
            Issuer = issuer,
            SerialNumber = certificate.SerialNumber,
            NotBefore = new DateTimeOffset(certificate.NotBefore),
            NotAfter = new DateTimeOffset(certificate.NotAfter),
            PublicKeyAlgorithm = DescribeKeyAlgorithm(certificate),
            PublicKeySize = GetKeySize(certificate),
            SignatureAlgorithm = certificate.SignatureAlgorithm.FriendlyName
                                 ?? certificate.SignatureAlgorithm.Value
                                 ?? "unknown",
            Sha1 = certificate.GetCertHashString(HashAlgorithmName.SHA1),
            Sha256 = certificate.GetCertHashString(HashAlgorithmName.SHA256),
            Schemes = scheme,
            IsSelfSigned = string.Equals(subject, issuer, StringComparison.Ordinal),
        };
    }

    private static string DescribeKeyAlgorithm(X509Certificate2 certificate)
    {
        if (certificate.GetRSAPublicKey() is not null)
        {
            return "RSA";
        }

        if (certificate.GetECDsaPublicKey() is not null)
        {
            Oid? oid = certificate.PublicKey.Oid;
            return oid?.Value switch
            {
                "1.2.840.10045.3.1.7" => "ECDSA P-256",
                "1.3.132.0.34" => "ECDSA P-384",
                "1.3.132.0.35" => "ECDSA P-521",
                _ => "ECDSA",
            };
        }

        if (certificate.GetDSAPublicKey() is not null)
        {
            return "DSA";
        }

        return certificate.PublicKey.Oid.FriendlyName ?? "unknown";
    }

    private static int GetKeySize(X509Certificate2 certificate)
    {
        if (certificate.GetRSAPublicKey() is { } rsa)
        {
            return rsa.KeySize;
        }

        if (certificate.GetECDsaPublicKey() is { } ecdsa)
        {
            return ecdsa.KeySize;
        }

        if (certificate.GetDSAPublicKey() is { } dsa)
        {
            return dsa.KeySize;
        }

        return 0;
    }

    private readonly struct DerCursor
    {
        public DerCursor(byte tag, int start, int contentStart, int contentEnd, int end)
        {
            Tag = tag;
            Start = start;
            ContentStart = contentStart;
            ContentEnd = contentEnd;
            End = end;
        }

        public byte Tag { get; }

        public int Start { get; }

        public int ContentStart { get; }

        public int ContentEnd { get; }

        public int End { get; }

        public static DerCursor Read(byte[] data, int offset)
        {
            if (offset + 2 > data.Length)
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
                    throw new InvalidDataException("Unsupported DER length.");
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

            return new DerCursor(tag, offset, contentStart, contentEnd, contentEnd);
        }
    }
}
