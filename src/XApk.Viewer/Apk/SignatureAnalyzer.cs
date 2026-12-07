using System.Buffers.Binary;
using System.IO.Compression;
using System.Security.Cryptography;
using System.Security.Cryptography.X509Certificates;
using System.Text;
using XApkViewer.Models;

namespace XApkViewer.Apk;

/// <summary>
/// Reads Android APK signing data: the JAR signature (v1), the APK Signature
/// Scheme blocks (v2/v3/v3.1) and the v4 sidecar. Scheme v2/v3 content digests and
/// signatures are verified against the bytes of the APK.
/// </summary>
internal static class SignatureAnalyzer
{
    private const int V2BlockId = unchecked((int)0x7109871a);
    private const int V3BlockId = unchecked((int)0xf05368c0);
    private const int V31BlockId = unchecked((int)0x1b93ad61);
    private const int SourceStampBlockId = unchecked((int)0x6dff800d);

    public static SignatureInfo Analyze(string path, ZipArchive archive, long fileLength, List<string> warnings)
    {
        var info = new SignatureInfo();
        var certificates = new List<(X509Certificate2 Certificate, string Scheme)>();

        ZipTail? tail = null;
        ApkSigningBlock? block = null;

        try
        {
            using var stream = OpenRead(path);
            tail = ZipTail.Locate(stream, fileLength);
            if (tail is null)
            {
                warnings.Add("Could not locate the ZIP end of central directory record.");
            }
            else
            {
                block = ApkSigningBlock.TryRead(stream, tail.CentralDirectoryOffset);
            }
        }
        catch (Exception ex) when (ex is IOException or InvalidDataException or EndOfStreamException)
        {
            warnings.Add("Signing block could not be read: " + ex.Message);
        }

        if (block is not null)
        {
            info.SigningBlockPresent = true;
            info.SigningBlockOffset = block.Offset;
            info.SigningBlockSize = block.Size;
            info.SigningBlockPairs = DescribePairs(block);
        }

        if (block is not null && tail is not null)
        {
            Dictionary<HashAlgorithmName, byte[]> digestCache = new();

            if (block.Pairs.TryGetValue(V2BlockId, out byte[]? v2))
            {
                SignatureSchemeInfo scheme = VerifyScheme(path, block, tail, v2, 2, "APK Signature Scheme v2", digestCache, certificates, warnings);
                info.Schemes.Add(scheme);
                info.V2Present = true;
            }

            if (block.Pairs.TryGetValue(V3BlockId, out byte[]? v3))
            {
                SignatureSchemeInfo scheme = VerifyScheme(path, block, tail, v3, 3, "APK Signature Scheme v3", digestCache, certificates, warnings);
                info.Schemes.Add(scheme);
                info.V3Present = true;
            }

            if (block.Pairs.TryGetValue(V31BlockId, out byte[]? v31))
            {
                SignatureSchemeInfo scheme = VerifyScheme(path, block, tail, v31, 3, "APK Signature Scheme v3.1", digestCache, certificates, warnings);
                info.Schemes.Add(scheme);
                info.V31Present = true;
            }
        }

        AnalyzeJarSignature(archive, certificates, info, warnings);

        if (File.Exists(path + ".idsig"))
        {
            info.V4Present = true;
        }

        foreach (SignatureSchemeInfo scheme in info.Schemes)
        {
            info.Details.Add(new Field(
                scheme.Name,
                scheme.Status,
                scheme.Error ?? $"digest {scheme.DigestAlgorithm}; signature {scheme.SignatureAlgorithm}"));
        }

        info.Details.Add(new Field("Signing block", info.SigningBlockPresent ? "present" : "absent",
            info.SigningBlockPresent ? $"{info.SigningBlockSize} bytes at offset {info.SigningBlockOffset}" : null));
        info.Details.Add(new Field("Signing block entries", info.SigningBlockPairs ?? "none"));
        info.Details.Add(new Field("v4 signature file (.idsig)", info.V4Present ? "present" : "absent"));
        info.Details.Add(new Field("v1 manifest entries", info.V1ManifestEntries == 0
            ? "none"
            : $"{info.V1VerifiedEntries} verified, {info.V1FailedEntries} failed"));
        if (info.V1Present)
        {
            info.Details.Add(new Field(
                "v1 signature (PKCS#7)",
                info.V1SignatureVerified == true ? "verified" : info.V1SignatureVerified == false ? "failed" : "not checked",
                info.V1SignatureError ?? (info.V1SignatureAlgorithm is null ? null : $"{info.V1DigestAlgorithm}; {info.V1SignatureAlgorithm}")));
        }

        bool modernVerified = info.Schemes.Any(s => s.SchemeVersion >= 2 && s.Verified);
        bool v1OnlyVerified = !modernVerified
                              && info.Schemes.Any(s => s.SchemeVersion == 1 && s.Verified)
                              && !info.V2Present
                              && !info.V3Present;

        info.Verified = modernVerified || v1OnlyVerified;

        if (!info.Schemes.Any(s => s.Present))
        {
            info.Status = "Not signed";
        }
        else if (modernVerified)
        {
            info.Status = "Verified";
        }
        else if (v1OnlyVerified)
        {
            info.Status = "Verified (v1 only)";
            warnings.Add("Only the legacy JAR signature is present; Android 11 and later require scheme v2 or newer.");
        }
        else
        {
            info.Status = "Signature invalid";
            info.Error = string.Join("; ", info.Schemes.Where(s => s.Present && !s.Verified).Select(s => $"{s.Name}: {s.Error}"));
        }

        if (info.Schemes.Count == 0)
        {
            info.Status = "Not signed";
        }

        DeduplicateCertificates(info, certificates, warnings);
        return info;
    }

    private static SignatureSchemeInfo VerifyScheme(
        string path,
        ApkSigningBlock block,
        ZipTail tail,
        byte[] value,
        int version,
        string name,
        Dictionary<HashAlgorithmName, byte[]> digestCache,
        List<(X509Certificate2 Certificate, string Scheme)> certificates,
        List<string> warnings)
    {
        var scheme = new SignatureSchemeInfo
        {
            SchemeVersion = version,
            Name = name,
            Present = true,
            BlockSize = value.Length,
        };

        try
        {
            int pos = 0;
            byte[] signersBlob = ReadLengthPrefixed(value, ref pos);

            var signers = new List<byte[]>();
            int signersPos = 0;
            while (signersPos < signersBlob.Length)
            {
                signers.Add(ReadLengthPrefixed(signersBlob, ref signersPos));
            }

            if (signers.Count == 0)
            {
                throw new InvalidDataException("the scheme contains no signers");
            }

            byte[] signer = signers[0];
            int signerPos = 0;
            byte[] signedData = ReadLengthPrefixed(signer, ref signerPos);

            if (version >= 3)
            {
                scheme.MinSdk = (int)ReadUInt32(signer, ref signerPos);
                scheme.MaxSdk = (int)ReadUInt32(signer, ref signerPos);
            }

            byte[] signatures = ReadLengthPrefixed(signer, ref signerPos);
            byte[] publicKey = ReadLengthPrefixed(signer, ref signerPos);

            int signedPos = 0;
            byte[] digestRecords = ReadLengthPrefixed(signedData, ref signedPos);
            byte[] certificateRecords = ReadLengthPrefixed(signedData, ref signedPos);
            if (version >= 3)
            {
                int signedMinSdk = (int)ReadUInt32(signedData, ref signedPos);
                int signedMaxSdk = (int)ReadUInt32(signedData, ref signedPos);
                scheme.MinSdk ??= signedMinSdk;
                scheme.MaxSdk ??= signedMaxSdk;
            }

            var digests = new List<(int Algorithm, byte[] Value)>();
            int digestPos = 0;
            while (digestPos < digestRecords.Length)
            {
                byte[] record = ReadLengthPrefixed(digestRecords, ref digestPos);
                int recordPos = 0;
                int algorithm = (int)ReadUInt32(record, ref recordPos);
                digests.Add((algorithm, ReadLengthPrefixed(record, ref recordPos)));
            }

            var certs = new List<X509Certificate2>();
            int certPos = 0;
            while (certPos < certificateRecords.Length)
            {
                X509Certificate2? certificate = CertificateReader.FromDer(ReadLengthPrefixed(certificateRecords, ref certPos));
                if (certificate is not null)
                {
                    certs.Add(certificate);
                }
            }

            var signatureRecords = new List<(int Algorithm, byte[] Value)>();
            int signaturePos = 0;
            while (signaturePos < signatures.Length)
            {
                byte[] record = ReadLengthPrefixed(signatures, ref signaturePos);
                int recordPos = 0;
                int algorithm = (int)ReadUInt32(record, ref recordPos);
                signatureRecords.Add((algorithm, ReadLengthPrefixed(record, ref recordPos)));
            }

            if (certs.Count == 0)
            {
                throw new InvalidDataException("no signing certificate is present in the signed data");
            }

            X509Certificate2 signerCertificate = certs[0];
            foreach (X509Certificate2 certificate in certs)
            {
                certificates.Add((certificate, name));
            }

            HashAlgorithmName hashAlgorithm = default;
            int chosenAlgorithm = 0;
            byte[]? expectedDigest = null;
            foreach ((int algorithm, byte[] digestBytes) in digests)
            {
                HashAlgorithmName candidate = HashForSignatureAlgorithm(algorithm);
                if (candidate == default || digestBytes.Length == 0)
                {
                    continue;
                }

                hashAlgorithm = candidate;
                chosenAlgorithm = algorithm;
                expectedDigest = digestBytes;
                break;
            }

            if (expectedDigest is null || hashAlgorithm == default)
            {
                throw new InvalidDataException("no supported content digest algorithm");
            }

            scheme.DigestAlgorithm = hashAlgorithm == HashAlgorithmName.SHA256 ? "SHA-256 (chunked)" : "SHA-512 (chunked)";
            scheme.SignatureAlgorithm = DescribeSignatureAlgorithm(chosenAlgorithm);

            if (!digestCache.TryGetValue(hashAlgorithm, out byte[]? computedDigest))
            {
                using var stream = OpenRead(path);
                computedDigest = ApkContentDigest.Compute(
                    stream,
                    block.Offset,
                    tail.CentralDirectoryOffset,
                    tail.CentralDirectorySize,
                    tail.EocdOffset,
                    (int)tail.EocdSize,
                    hashAlgorithm);
                digestCache[hashAlgorithm] = computedDigest;
            }

            bool digestMatches = CryptographicOperations.FixedTimeEquals(computedDigest, expectedDigest);

            bool signatureMatches = false;
            (int Algorithm, byte[] Value) matchingSignature = signatureRecords.FirstOrDefault(s => s.Algorithm == chosenAlgorithm);
            if (matchingSignature.Value is not null)
            {
                signatureMatches = VerifySignature(signerCertificate, signedData, matchingSignature.Value, chosenAlgorithm);
            }
            else
            {
                // Fall back to any supported signature record so a mismatched
                // algorithm set is still reported with a meaningful result.
                foreach ((int algorithm, byte[] signature) in signatureRecords)
                {
                    if (HashForSignatureAlgorithm(algorithm) != default
                        && VerifySignature(signerCertificate, signedData, signature, algorithm))
                    {
                        signatureMatches = true;
                        scheme.SignatureAlgorithm = DescribeSignatureAlgorithm(algorithm);
                        break;
                    }
                }
            }

            bool keyMatches = PublicKeyMatches(signerCertificate, publicKey);

            if (!digestMatches)
            {
                scheme.Error = "content digest mismatch (the APK has been modified since signing, or the digest algorithm is unsupported)";
            }
            else if (!signatureMatches)
            {
                scheme.Error = "signature verification failed with the signing certificate";
            }
            else if (!keyMatches)
            {
                scheme.Error = "public key in the signed data does not match the signing certificate";
            }

            scheme.Verified = digestMatches && signatureMatches && keyMatches;
        }
        catch (Exception ex) when (ex is InvalidDataException or IndexOutOfRangeException or ArgumentOutOfRangeException
                                       or CryptographicException or IOException or EndOfStreamException)
        {
            scheme.Verified = false;
            scheme.Error ??= ex.Message;
            warnings.Add($"{name} could not be verified: {ex}");
        }

        return scheme;
    }

    private static bool PublicKeyMatches(X509Certificate2 certificate, byte[] publicKey)
    {
        try
        {
            byte[] encoded = certificate.PublicKey.ExportSubjectPublicKeyInfo();
            return encoded.AsSpan().SequenceEqual(publicKey);
        }
        catch (CryptographicException)
        {
            return false;
        }
    }

    private static bool VerifySignature(X509Certificate2 certificate, byte[] data, byte[] signature, int algorithm)
    {
        try
        {
            switch (algorithm)
            {
                case 0x0101:
                    return certificate.GetRSAPublicKey()?.VerifyData(data, signature, HashAlgorithmName.SHA256, RSASignaturePadding.Pss) == true;
                case 0x0102:
                    return certificate.GetRSAPublicKey()?.VerifyData(data, signature, HashAlgorithmName.SHA512, RSASignaturePadding.Pss) == true;
                case 0x0103:
                    return certificate.GetRSAPublicKey()?.VerifyData(data, signature, HashAlgorithmName.SHA256, RSASignaturePadding.Pkcs1) == true;
                case 0x0104:
                    return certificate.GetRSAPublicKey()?.VerifyData(data, signature, HashAlgorithmName.SHA512, RSASignaturePadding.Pkcs1) == true;
                case 0x0201:
                    return certificate.GetECDsaPublicKey()?.VerifyData(data, signature, HashAlgorithmName.SHA256, DSASignatureFormat.Rfc3279DerSequence) == true;
                case 0x0202:
                    return certificate.GetECDsaPublicKey()?.VerifyData(data, signature, HashAlgorithmName.SHA512, DSASignatureFormat.Rfc3279DerSequence) == true;
                case 0x0301:
                    return certificate.GetDSAPublicKey()?.VerifyData(data, signature, HashAlgorithmName.SHA256, DSASignatureFormat.Rfc3279DerSequence) == true;
                default:
                    return false;
            }
        }
        catch (CryptographicException)
        {
            return false;
        }
    }

    private static string DescribeSignatureAlgorithm(int algorithm) => algorithm switch
    {
        0x0101 => "RSASSA-PSS SHA-256",
        0x0102 => "RSASSA-PSS SHA-512",
        0x0103 => "RSA PKCS#1 v1.5 SHA-256",
        0x0104 => "RSA PKCS#1 v1.5 SHA-512",
        0x0201 => "ECDSA SHA-256",
        0x0202 => "ECDSA SHA-512",
        0x0301 => "DSA SHA-256",
        _ => $"0x{algorithm:x4}",
    };

    private static HashAlgorithmName HashForSignatureAlgorithm(int algorithm) => algorithm switch
    {
        0x0101 or 0x0103 or 0x0201 or 0x0301 => HashAlgorithmName.SHA256,
        0x0102 or 0x0104 or 0x0202 => HashAlgorithmName.SHA512,
        _ => default,
    };

    private static void AnalyzeJarSignature(
        ZipArchive archive,
        List<(X509Certificate2 Certificate, string Scheme)> certificates,
        SignatureInfo info,
        List<string> warnings)
    {
        var signatureBlocks = archive.Entries
            .Where(e => e.FullName.StartsWith("META-INF/", StringComparison.OrdinalIgnoreCase)
                        && (e.FullName.EndsWith(".RSA", StringComparison.OrdinalIgnoreCase)
                            || e.FullName.EndsWith(".DSA", StringComparison.OrdinalIgnoreCase)
                            || e.FullName.EndsWith(".EC", StringComparison.OrdinalIgnoreCase)))
            .ToList();

        var signatureFiles = archive.Entries
            .Where(e => e.FullName.StartsWith("META-INF/", StringComparison.OrdinalIgnoreCase)
                        && e.FullName.EndsWith(".SF", StringComparison.OrdinalIgnoreCase))
            .ToList();

        ZipArchiveEntry? manifestEntry = archive.GetEntry("META-INF/MANIFEST.MF");

        info.V1Present = signatureBlocks.Count > 0 || (signatureFiles.Count > 0 && manifestEntry is not null);

        var jarCertificates = new List<X509Certificate2>();
        var blockContents = new Dictionary<string, byte[]>(StringComparer.OrdinalIgnoreCase);

        foreach (ZipArchiveEntry entry in signatureBlocks)
        {
            try
            {
                byte[] bytes = ReadEntry(entry, 8 * 1024 * 1024);
                blockContents[entry.FullName] = bytes;
                foreach (X509Certificate2 certificate in CertificateReader.FromPkcs7(bytes))
                {
                    jarCertificates.Add(certificate);
                    certificates.Add((certificate, "v1"));
                }
            }
            catch (Exception ex) when (ex is IOException or InvalidDataException)
            {
                warnings.Add($"Could not read {entry.FullName}: {ex.Message}");
            }
        }

        if (manifestEntry is null)
        {
            return;
        }

        try
        {
            byte[] manifestBytes = ReadEntry(manifestEntry, 64 * 1024 * 1024);
            (int verified, int failed, int total, HashSet<string> manifestNames, string manifestDigestName) =
                VerifyManifestDigests(archive, manifestBytes);
            info.V1VerifiedEntries = verified;
            info.V1FailedEntries = failed;
            info.V1ManifestEntries = total;
            info.V1ManifestDigestAlgorithm = manifestDigestName;
            info.V1ManifestVerified = total > 0 && failed == 0;

            int uncovered = 0;
            foreach (ZipArchiveEntry entry in archive.Entries)
            {
                if (entry.FullName.EndsWith("/", StringComparison.Ordinal)
                    || entry.FullName.StartsWith("META-INF/", StringComparison.OrdinalIgnoreCase))
                {
                    continue;
                }

                if (!manifestNames.Contains(entry.FullName))
                {
                    uncovered++;
                }
            }

            info.V1UncoveredEntries = uncovered;
            if (uncovered > 0)
            {
                warnings.Add($"{uncovered} ZIP entries are not listed in the JAR manifest and are therefore not protected by the v1 signature.");
            }

            if (total == 0)
            {
                info.V1ManifestVerified = null;
            }
            else if (failed > 0)
            {
                warnings.Add($"{failed} of {total} JAR manifest entries failed digest verification.");
            }

            foreach (ZipArchiveEntry sf in signatureFiles)
            {
                byte[] sfBytes = ReadEntry(sf, 16 * 1024 * 1024);
                info.V1SignatureFile = sf.FullName;
                info.V1SignatureFileDigest = VerifySignatureFileDigest(sfBytes, manifestBytes);

                string baseName = Path.GetFileNameWithoutExtension(sf.FullName);
                ZipArchiveEntry? matchingBlock = signatureBlocks.FirstOrDefault(b =>
                    string.Equals(Path.GetFileNameWithoutExtension(b.FullName), baseName, StringComparison.OrdinalIgnoreCase))
                    ?? signatureBlocks.FirstOrDefault();

                if (matchingBlock is not null && blockContents.TryGetValue(matchingBlock.FullName, out byte[]? pkcs7))
                {
                    Pkcs7VerificationResult pkcs7Result = Pkcs7Verifier.Verify(pkcs7, sfBytes, jarCertificates);
                    info.V1SignatureVerified = pkcs7Result.Valid;
                    info.V1SignatureError = pkcs7Result.Error;
                    info.V1DigestAlgorithm = pkcs7Result.DigestAlgorithm;
                    info.V1SignatureAlgorithm = pkcs7Result.SignatureAlgorithm;
                    if (!pkcs7Result.Valid)
                    {
                        warnings.Add("JAR signature verification failed: " + (pkcs7Result.Error ?? "unknown error"));
                    }
                }

                break;
            }
        }
        catch (Exception ex) when (ex is IOException or InvalidDataException)
        {
            warnings.Add("JAR manifest verification failed: " + ex.Message);
        }

        bool manifestOk = info.V1ManifestVerified != false;
        bool signatureOk = info.V1SignatureVerified == true;
        bool digestOk = info.V1SignatureFileDigest != false;
        bool coverageOk = info.V1UncoveredEntries == 0;

        info.Schemes.Insert(0, new SignatureSchemeInfo
        {
            SchemeVersion = 1,
            Name = "JAR signing (v1)",
            Present = info.V1Present,
            Verified = signatureOk && manifestOk && digestOk && coverageOk,
            DigestAlgorithm = info.V1ManifestEntries > 0
                ? $"{info.V1ManifestDigestAlgorithm} · {info.V1ManifestEntries} entries"
                : "no manifest entry digests",
            SignatureAlgorithm = string.IsNullOrEmpty(info.V1SignatureAlgorithm) || info.V1SignatureAlgorithm == "unknown"
                ? "PKCS#7"
                : info.V1SignatureAlgorithm,
            Error = info.V1SignatureError
                    ?? (info.V1ManifestVerified == false ? "manifest digest mismatch" : null)
                    ?? (info.V1SignatureFileDigest == false ? "signature file digest mismatch" : null)
                    ?? (info.V1UncoveredEntries > 0 ? $"{info.V1UncoveredEntries} entries are not covered by the JAR manifest" : null),
        });
    }

    private static (int Verified, int Failed, int Total, HashSet<string> Names, string DigestName) VerifyManifestDigests(
        ZipArchive archive,
        byte[] manifestBytes)
    {
        string text = Encoding.UTF8.GetString(manifestBytes);
        List<string> lines = UnfoldLines(text);

        var sections = new List<Dictionary<string, string>>();
        var current = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);

        foreach (string line in lines)
        {
            if (line.Length == 0)
            {
                if (current.Count > 0)
                {
                    sections.Add(current);
                    current = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
                }

                continue;
            }

            int colon = line.IndexOf(':', StringComparison.Ordinal);
            if (colon <= 0)
            {
                continue;
            }

            string key = line[..colon].Trim();
            string value = line[(colon + 1)..].Trim();
            current[key] = value;
        }

        if (current.Count > 0)
        {
            sections.Add(current);
        }

        int verified = 0;
        int failed = 0;
        int total = 0;
        var names = new HashSet<string>(StringComparer.Ordinal);
        var algorithmCounts = new Dictionary<string, int>(StringComparer.Ordinal);

        foreach (Dictionary<string, string> section in sections)
        {
            if (!section.TryGetValue("Name", out string? name) || string.IsNullOrWhiteSpace(name))
            {
                continue;
            }

            names.Add(name);

            string? digestValue = null;
            HashAlgorithmName algorithm = default;
            string algorithmName = "SHA-256";
            if (section.TryGetValue("SHA-256-Digest", out digestValue)
                || section.TryGetValue("SHA256-Digest", out digestValue))
            {
                algorithm = HashAlgorithmName.SHA256;
                algorithmName = "SHA-256";
            }
            else if (section.TryGetValue("SHA-1-Digest", out digestValue)
                     || section.TryGetValue("SHA1-Digest", out digestValue))
            {
                algorithm = HashAlgorithmName.SHA1;
                algorithmName = "SHA-1";
            }
            else if (section.TryGetValue("SHA-512-Digest", out digestValue)
                     || section.TryGetValue("SHA512-Digest", out digestValue))
            {
                algorithm = HashAlgorithmName.SHA512;
                algorithmName = "SHA-512";
            }
            else
            {
                continue;
            }

            algorithmCounts[algorithmName] = algorithmCounts.TryGetValue(algorithmName, out int seen) ? seen + 1 : 1;

            total++;
            ZipArchiveEntry? entry = archive.GetEntry(name);
            if (entry is null)
            {
                failed++;
                continue;
            }

            try
            {
                byte[] expected;
                try
                {
                    expected = Convert.FromBase64String(digestValue);
                }
                catch (FormatException)
                {
                    failed++;
                    continue;
                }

                using Stream stream = entry.Open();
                byte[] actual = algorithm == HashAlgorithmName.SHA256
                    ? SHA256.HashData(stream)
                    : algorithm == HashAlgorithmName.SHA1
                        ? SHA1.HashData(stream)
                        : SHA512.HashData(stream);

                if (CryptographicOperations.FixedTimeEquals(actual, expected))
                {
                    verified++;
                }
                else
                {
                    failed++;
                }
            }
            catch (IOException)
            {
                failed++;
            }
        }

        return (verified, failed, total, names, DigestName());

        string DigestName() => algorithmCounts.Count == 0
            ? "no digest"
            : algorithmCounts.OrderByDescending(pair => pair.Value).First().Key;
    }

    private static bool? VerifySignatureFileDigest(byte[] signatureFileBytes, byte[] manifestBytes)
    {
        string text = Encoding.UTF8.GetString(signatureFileBytes);
        foreach (string line in UnfoldLines(text))
        {
            int colon = line.IndexOf(':', StringComparison.Ordinal);
            if (colon <= 0)
            {
                continue;
            }

            string key = line[..colon].Trim();
            string value = line[(colon + 1)..].Trim();
            if (key is "SHA-256-Digest-Manifest" or "SHA256-Digest-Manifest"
                or "SHA1-Digest-Manifest" or "SHA-1-Digest-Manifest"
                or "SHA-512-Digest-Manifest" or "SHA512-Digest-Manifest")
            {
                try
                {
                    byte[] expected = Convert.FromBase64String(value);
                    byte[] actual = key.Contains("256", StringComparison.Ordinal)
                        ? SHA256.HashData(manifestBytes)
                        : key.Contains('1', StringComparison.Ordinal) && !key.Contains("512", StringComparison.Ordinal)
                            ? SHA1.HashData(manifestBytes)
                            : SHA512.HashData(manifestBytes);
                    return CryptographicOperations.FixedTimeEquals(actual, expected);
                }
                catch (FormatException)
                {
                    return null;
                }
            }
        }

        return null;
    }

    private static List<string> UnfoldLines(string text)
    {
        var result = new List<string>();
        foreach (string raw in text.Replace("\r\n", "\n").Replace('\r', '\n').Split('\n'))
        {
            if (raw.Length > 0 && raw[0] == ' ' && result.Count > 0)
            {
                result[^1] += raw[1..];
            }
            else
            {
                result.Add(raw);
            }
        }

        return result;
    }

    private static byte[] ReadEntry(ZipArchiveEntry entry, int limit)
    {
        using Stream stream = entry.Open();
        using var memory = new MemoryStream();
        var buffer = new byte[64 * 1024];
        int total = 0;
        int read;
        while ((read = stream.Read(buffer, 0, buffer.Length)) > 0)
        {
            total += read;
            if (total > limit)
            {
                throw new InvalidDataException($"entry {entry.FullName} is larger than the {limit} byte limit");
            }

            memory.Write(buffer, 0, read);
        }

        return memory.ToArray();
    }

    private static void DeduplicateCertificates(
        SignatureInfo info,
        List<(X509Certificate2 Certificate, string Scheme)> certificates,
        List<string> warnings)
    {
        var byFingerprint = new Dictionary<string, CertificateInfo>(StringComparer.OrdinalIgnoreCase);
        var schemeMap = new Dictionary<string, List<string>>(StringComparer.OrdinalIgnoreCase);

        foreach ((X509Certificate2 certificate, string scheme) in certificates)
        {
            CertificateInfo described = CertificateReader.Describe(certificate, scheme);
            if (!byFingerprint.ContainsKey(described.Sha256))
            {
                byFingerprint[described.Sha256] = described;
                schemeMap[described.Sha256] = new List<string>();
            }

            if (!schemeMap[described.Sha256].Contains(scheme))
            {
                schemeMap[described.Sha256].Add(scheme);
            }

            certificate.Dispose();
        }

        foreach ((string fingerprint, CertificateInfo certificate) in byFingerprint)
        {
            certificate.Schemes = string.Join(", ", schemeMap[fingerprint]);
            info.Certificates.Add(certificate);
        }

        if (info.Certificates.Count == 0)
        {
            warnings.Add("No signing certificate could be extracted.");
        }
    }

    private static string DescribePairs(ApkSigningBlock block)
    {
        var parts = new List<string>();
        foreach ((int id, byte[] value) in block.Pairs)
        {
            string name = id switch
            {
                V2BlockId => "v2",
                V3BlockId => "v3",
                V31BlockId => "v3.1",
                SourceStampBlockId => "source stamp",
                _ => $"0x{id:x8}",
            };

            parts.Add($"{name}: {value.Length} bytes");
        }

        return parts.Count == 0 ? "none" : string.Join(", ", parts);
    }

    private static FileStream OpenRead(string path) =>
        new(path, FileMode.Open, FileAccess.Read, FileShare.Read, 1 << 20, FileOptions.SequentialScan);

    private static byte[] ReadLengthPrefixed(byte[] data, ref int pos)
    {
        uint length = ReadUInt32(data, ref pos);
        if (length > (uint)(data.Length - pos))
        {
            throw new InvalidDataException("length prefix exceeds the available data");
        }

        var value = new byte[length];
        Buffer.BlockCopy(data, pos, value, 0, (int)length);
        pos += (int)length;
        return value;
    }

    private static uint ReadUInt32(byte[] data, ref int pos)
    {
        if (pos + 4 > data.Length)
        {
            throw new InvalidDataException("truncated length prefix");
        }

        uint value = BinaryPrimitives.ReadUInt32LittleEndian(data.AsSpan(pos, 4));
        pos += 4;
        return value;
    }
}
