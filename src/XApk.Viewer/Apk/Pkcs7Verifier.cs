using System.Security.Cryptography;
using System.Security.Cryptography.X509Certificates;

namespace XApkViewer.Apk;

internal sealed class Pkcs7VerificationResult
{
    public bool Valid { get; set; }

    public string? Error { get; set; }

    public string DigestAlgorithm { get; set; } = "unknown";

    public string SignatureAlgorithm { get; set; } = "unknown";

    public X509Certificate2? Signer { get; set; }
}

/// <summary>
/// Verifies the PKCS#7 SignedData block of a JAR signature (META-INF/*.RSA),
/// including the message digest attribute when authenticated attributes are used.
/// </summary>
internal static class Pkcs7Verifier
{
    private const string OidMessageDigest = "1.2.840.113549.1.9.4";

    public static Pkcs7VerificationResult Verify(
        byte[] pkcs7,
        byte[] content,
        IReadOnlyList<X509Certificate2> certificates)
    {
        try
        {
            DerElement outer = DerElement.Read(pkcs7, 0);
            if (outer.Tag != 0x30)
            {
                return Fail("the signature block is not a PKCS#7 ContentInfo structure");
            }

            DerElement wrapper = default;
            bool foundWrapper = false;
            foreach (DerElement child in outer.Children(pkcs7))
            {
                if (child.Tag == 0xA0)
                {
                    wrapper = child;
                    foundWrapper = true;
                    break;
                }
            }

            if (!foundWrapper)
            {
                return Fail("the signature block contains no SignedData content");
            }

            DerElement signedData = DerElement.Read(pkcs7, wrapper.ContentStart);
            if (signedData.Tag != 0x30)
            {
                return Fail("the SignedData element is malformed");
            }

            DerElement signerInfos = default;
            bool foundSignerInfos = false;
            foreach (DerElement child in signedData.Children(pkcs7))
            {
                if (child.Tag == 0x31)
                {
                    signerInfos = child;
                    foundSignerInfos = true;
                }
            }

            if (!foundSignerInfos)
            {
                return Fail("the SignedData element contains no signer information");
            }

            List<DerElement> signers = signerInfos.Children(pkcs7);
            if (signers.Count == 0)
            {
                return Fail("the signature block contains no signer");
            }

            DerElement signerInfo = signers[0];
            List<DerElement> fields = signerInfo.Children(pkcs7);
            if (fields.Count < 5)
            {
                return Fail("the signer information is truncated");
            }

            DerElement digestAlgorithm = fields[2];
            if (digestAlgorithm.Tag != 0x30)
            {
                return Fail("the digest algorithm identifier is malformed");
            }

            int index = 3;
            DerElement? authenticatedAttributes = null;
            if (fields[index].Tag == 0xA0)
            {
                authenticatedAttributes = fields[index];
                index++;
            }

            if (index + 1 >= fields.Count)
            {
                return Fail("the signer information is incomplete");
            }

            DerElement signatureAlgorithm = fields[index];
            DerElement encryptedDigest = fields[index + 1];
            if (encryptedDigest.Tag != 0x04)
            {
                return Fail("the encrypted digest is malformed");
            }

            string digestOid = AlgorithmOid(digestAlgorithm, pkcs7);
            string signatureOid = AlgorithmOid(signatureAlgorithm, pkcs7);
            HashAlgorithmName hash = HashForOid(digestOid);
            if (hash == default)
            {
                hash = HashForSignatureOid(signatureOid);
            }

            var result = new Pkcs7VerificationResult
            {
                DigestAlgorithm = DescribeDigest(hash),
                SignatureAlgorithm = DescribeSignature(signatureOid),
            };

            if (hash == default)
            {
                result.Error = "unsupported digest algorithm";
                return result;
            }

            byte[] dataToVerify = authenticatedAttributes is { } attributes
                ? RetagAsSet(pkcs7, attributes)
                : content;

            if (authenticatedAttributes is { } attrs)
            {
                byte[]? messageDigest = FindMessageDigest(pkcs7, attrs);
                if (messageDigest is null)
                {
                    result.Error = "the signed attributes contain no message digest";
                    return result;
                }

                byte[] actualDigest = Hash(hash, content);
                if (!CryptographicOperations.FixedTimeEquals(actualDigest, messageDigest))
                {
                    result.Error = "the message digest of the signature file does not match";
                    return result;
                }
            }

            byte[] signature = encryptedDigest.Content(pkcs7);
            foreach (X509Certificate2 certificate in certificates)
            {
                if (VerifyWithCertificate(certificate, dataToVerify, signature, hash, signatureOid))
                {
                    result.Valid = true;
                    result.Signer = certificate;
                    return result;
                }
            }

            result.Error = "no certificate in the signature block verifies the signature";
            return result;
        }
        catch (Exception ex) when (ex is InvalidDataException or ArgumentOutOfRangeException
                                       or IndexOutOfRangeException or CryptographicException)
        {
            return Fail(ex.Message);
        }
    }

    private static Pkcs7VerificationResult Fail(string error) => new() { Valid = false, Error = error };

    private static byte[] RetagAsSet(byte[] data, DerElement element)
    {
        byte[] encoded = element.WholeElement(data);
        encoded[0] = 0x31; // SET OF
        return encoded;
    }

    private static byte[]? FindMessageDigest(byte[] data, DerElement attributes)
    {
        foreach (DerElement attribute in attributes.Children(data))
        {
            if (attribute.Tag != 0x30)
            {
                continue;
            }

            List<DerElement> fields = attribute.Children(data);
            if (fields.Count < 2 || fields[0].ReadOid(data) != OidMessageDigest)
            {
                continue;
            }

            foreach (DerElement value in fields[1].Children(data))
            {
                if (value.Tag == 0x04)
                {
                    return value.Content(data);
                }
            }
        }

        return null;
    }

    private static bool VerifyWithCertificate(
        X509Certificate2 certificate,
        byte[] data,
        byte[] signature,
        HashAlgorithmName hash,
        string signatureOid)
    {
        try
        {
            if (signatureOid == "1.2.840.113549.1.1.10")
            {
                return certificate.GetRSAPublicKey()?.VerifyData(data, signature, hash, RSASignaturePadding.Pss) == true;
            }

            if (signatureOid.StartsWith("1.2.840.113549.1.1", StringComparison.Ordinal)
                || signatureOid == "1.3.14.3.2.29")
            {
                return certificate.GetRSAPublicKey()?.VerifyData(data, signature, hash, RSASignaturePadding.Pkcs1) == true;
            }

            if (signatureOid.StartsWith("1.2.840.10045.4", StringComparison.Ordinal))
            {
                return certificate.GetECDsaPublicKey()?.VerifyData(data, signature, hash, DSASignatureFormat.Rfc3279DerSequence) == true;
            }

            if (signatureOid.StartsWith("1.2.840.10040.4.3", StringComparison.Ordinal)
                || signatureOid.StartsWith("2.16.840.1.101.3.4.3", StringComparison.Ordinal))
            {
                return certificate.GetDSAPublicKey()?.VerifyData(data, signature, hash, DSASignatureFormat.Rfc3279DerSequence) == true;
            }

            return false;
        }
        catch (CryptographicException)
        {
            return false;
        }
    }

    private static string AlgorithmOid(DerElement algorithmIdentifier, byte[] data)
    {
        foreach (DerElement child in algorithmIdentifier.Children(data))
        {
            if (child.Tag == 0x06)
            {
                return child.ReadOid(data);
            }
        }

        return string.Empty;
    }

    private static HashAlgorithmName HashForOid(string oid) => oid switch
    {
        "1.3.14.3.2.26" => HashAlgorithmName.SHA1,
        "2.16.840.1.101.3.4.2.1" => HashAlgorithmName.SHA256,
        "2.16.840.1.101.3.4.2.2" => HashAlgorithmName.SHA384,
        "2.16.840.1.101.3.4.2.3" => HashAlgorithmName.SHA512,
        _ => default,
    };

    private static HashAlgorithmName HashForSignatureOid(string oid) => oid switch
    {
        "1.2.840.113549.1.1.5" or "1.3.14.3.2.29" or "1.2.840.10045.4.1" or "1.2.840.10040.4.3" => HashAlgorithmName.SHA1,
        "1.2.840.113549.1.1.11" or "1.2.840.10045.4.3.2" or "2.16.840.1.101.3.4.3.2" => HashAlgorithmName.SHA256,
        "1.2.840.113549.1.1.12" or "1.2.840.10045.4.3.3" => HashAlgorithmName.SHA384,
        "1.2.840.113549.1.1.13" or "1.2.840.10045.4.3.4" => HashAlgorithmName.SHA512,
        _ => default,
    };

    private static string DescribeDigest(HashAlgorithmName hash) => hash.Name switch
    {
        "SHA1" => "SHA-1",
        "SHA256" => "SHA-256",
        "SHA384" => "SHA-384",
        "SHA512" => "SHA-512",
        _ => "unknown",
    };

    private static string DescribeSignature(string oid) => oid switch
    {
        "1.2.840.113549.1.1.1" => "RSA PKCS#1 v1.5",
        "1.2.840.113549.1.1.5" => "RSA PKCS#1 v1.5 SHA-1",
        "1.2.840.113549.1.1.11" => "RSA PKCS#1 v1.5 SHA-256",
        "1.2.840.113549.1.1.12" => "RSA PKCS#1 v1.5 SHA-384",
        "1.2.840.113549.1.1.13" => "RSA PKCS#1 v1.5 SHA-512",
        "1.2.840.113549.1.1.10" => "RSASSA-PSS",
        "1.2.840.10045.4.1" => "ECDSA SHA-1",
        "1.2.840.10045.4.3.2" => "ECDSA SHA-256",
        "1.2.840.10045.4.3.3" => "ECDSA SHA-384",
        "1.2.840.10045.4.3.4" => "ECDSA SHA-512",
        "1.2.840.10040.4.3" => "DSA SHA-1",
        "2.16.840.1.101.3.4.3.2" => "DSA SHA-256",
        _ => string.IsNullOrEmpty(oid) ? "unknown" : oid,
    };

    private static byte[] Hash(HashAlgorithmName hash, byte[] data) => hash.Name switch
    {
        "SHA1" => SHA1.HashData(data),
        "SHA256" => SHA256.HashData(data),
        "SHA384" => SHA384.HashData(data),
        "SHA512" => SHA512.HashData(data),
        _ => SHA256.HashData(data),
    };
}
