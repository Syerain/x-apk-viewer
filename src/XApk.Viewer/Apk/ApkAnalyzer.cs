using System.Diagnostics;
using System.IO.Compression;
using System.Security.Cryptography;
using XApkViewer.Models;

namespace XApkViewer.Apk;

/// <summary>
/// Aggregates every piece of metadata the viewer displays: ZIP layout, binary
/// manifest, resource table, DEX headers, contents, signatures and derived issues.
/// The analysis is read only and never extracts files to disk.
/// </summary>
public static class ApkAnalyzer
{
    private static readonly string[] CategoryOrder =
    {
        "DEX bytecode",
        "Resources",
        "Native libraries",
        "Assets",
        "Resource table",
        "Manifest",
        "META-INF metadata",
        "Other",
    };

    public static ApkReport Analyze(string path, Action<string>? progress = null)
    {
        var stopwatch = Stopwatch.StartNew();
        var report = new ApkReport();
        var warnings = new List<string>();

        string fullPath = Path.GetFullPath(path);
        if (!File.Exists(fullPath))
        {
            throw new FileNotFoundException("The selected file does not exist.", fullPath);
        }

        var fileInfo = new FileInfo(fullPath);
        report.FilePath = fullPath;
        report.FileSize = fileInfo.Length;
        report.FileModified = new DateTimeOffset(fileInfo.LastWriteTime);

        progress?.Invoke("Computing file hashes");
        (string md5, string sha1, string sha256) = ComputeHashes(fullPath);
        report.Md5 = md5;
        report.Sha1 = sha1;
        report.Sha256 = sha256;

        using var stream = new FileStream(fullPath, FileMode.Open, FileAccess.Read, FileShare.Read, 1 << 20, FileOptions.RandomAccess);
        using var zip = new ZipArchive(stream, ZipArchiveMode.Read, leaveOpen: true);

        progress?.Invoke("Reading ZIP structure");
        report.Zip = ReadZipInfo(fullPath, report.FileSize, zip);

        Dictionary<string, ZipCentralEntry> centralEntries = ReadCentralEntries(fullPath, report.Zip, stream);

        progress?.Invoke("Decoding AndroidManifest.xml");
        ZipArchiveEntry? manifestEntry = FindEntry(zip, "AndroidManifest.xml");
        if (manifestEntry is null)
        {
            throw new InvalidDataException("AndroidManifest.xml was not found. The file is not an APK, or the archive is damaged.");
        }

        ResourceTable? resources = null;
        ZipArchiveEntry? resourceEntry = FindEntry(zip, "resources.arsc");
        if (resourceEntry is not null)
        {
            try
            {
                byte[] resourceBytes = ReadEntryBytes(resourceEntry, 96 * 1024 * 1024);
                resources = ResourceTable.TryParse(resourceBytes);
            }
            catch (Exception ex) when (ex is IOException or InvalidDataException)
            {
                warnings.Add("resources.arsc could not be read: " + ex.Message);
            }
        }

        try
        {
            byte[] manifestBytes = ReadEntryBytes(manifestEntry, 32 * 1024 * 1024);
            AxmlDocument document = AxmlParser.Parse(manifestBytes);
            report.Manifest = ManifestParser.Parse(document, resources);
        }
        catch (Exception ex) when (ex is InvalidDataException or ArgumentOutOfRangeException or IndexOutOfRangeException)
        {
            warnings.Add("AndroidManifest.xml could not be decoded: " + ex.Message);
            report.Issues.Add(new Issue(IssueSeverity.Critical, "Manifest could not be decoded", ex.Message));
        }

        if (resources is not null)
        {
            report.Resources = new ResourceInfo
            {
                Present = true,
                PackageCount = resources.PackageCount,
                TypeCount = resources.TypeCount,
                EntryCount = resources.EntryCount,
                ConfigCount = resources.ConfigCount,
                PackageNames = string.Join(", ", resources.PackageNames),
            };
        }

        progress?.Invoke("Extracting application icon");
        try
        {
            (byte[]? iconBytes, string? iconPath) = LoadIcon(zip, resources, report.Manifest);
            report.IconBytes = iconBytes;
            report.IconEntryPath = iconPath;
        }
        catch (Exception ex) when (ex is IOException or InvalidDataException)
        {
            warnings.Add("Application icon could not be extracted: " + ex.Message);
        }

        progress?.Invoke("Reading DEX headers and contents");
        AnalyzeContents(zip, report, centralEntries);

        progress?.Invoke("Verifying signatures");
        try
        {
            report.Signature = SignatureAnalyzer.Analyze(fullPath, zip, report.FileSize, warnings);
        }
        catch (Exception ex) when (ex is IOException or InvalidDataException or CryptographicException or UnauthorizedAccessException)
        {
            warnings.Add("Signature analysis failed: " + ex.Message);
            report.Signature = new SignatureInfo { Status = "Verification failed", Error = ex.Message };
        }

        progress?.Invoke("Building report");
        BuildIssues(report, resources);

        foreach (string warning in warnings)
        {
            report.Issues.Add(new Issue(IssueSeverity.Info, "Analysis note", warning));
        }

        stopwatch.Stop();
        report.Duration = stopwatch.Elapsed;
        report.AnalyzedAt = DateTimeOffset.Now;
        return report;
    }

    private static (string Md5, string Sha1, string Sha256) ComputeHashes(string path)
    {
        using var stream = new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.Read, 1 << 20, FileOptions.SequentialScan);
        using var md5 = IncrementalHash.CreateHash(HashAlgorithmName.MD5);
        using var sha1 = IncrementalHash.CreateHash(HashAlgorithmName.SHA1);
        using var sha256 = IncrementalHash.CreateHash(HashAlgorithmName.SHA256);

        var buffer = new byte[1 << 20];
        int read;
        while ((read = stream.Read(buffer, 0, buffer.Length)) > 0)
        {
            md5.AppendData(buffer, 0, read);
            sha1.AppendData(buffer, 0, read);
            sha256.AppendData(buffer, 0, read);
        }

        return (Convert.ToHexString(md5.GetHashAndReset()),
            Convert.ToHexString(sha1.GetHashAndReset()),
            Convert.ToHexString(sha256.GetHashAndReset()));
    }

    private static ZipInfo ReadZipInfo(string path, long length, ZipArchive zip)
    {
        var info = new ZipInfo
        {
            EntryCount = zip.Entries.Count,
            Comment = string.IsNullOrEmpty(zip.Comment) ? null : zip.Comment,
        };

        using var stream = new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.Read, 4096, FileOptions.RandomAccess);
        ZipTail? tail = ZipTail.Locate(stream, length);
        if (tail is not null)
        {
            info.CentralDirectoryOffset = tail.CentralDirectoryOffset;
            info.CentralDirectorySize = tail.CentralDirectorySize;
            info.EndOfCentralDirectoryOffset = tail.EocdOffset;
            info.IsZip64 = tail.IsZip64;
        }

        return info;
    }

    private static Dictionary<string, ZipCentralEntry> ReadCentralEntries(string path, ZipInfo zip, Stream stream)
    {
        try
        {
            return ZipCentralDirectory.Read(stream, zip.CentralDirectoryOffset, zip.CentralDirectorySize);
        }
        catch (Exception ex) when (ex is IOException or InvalidDataException or EndOfStreamException)
        {
            return new Dictionary<string, ZipCentralEntry>(StringComparer.Ordinal);
        }
    }

    private static void AnalyzeContents(
        ZipArchive zip,
        ApkReport report,
        Dictionary<string, ZipCentralEntry> centralEntries)
    {
        var contents = report.Contents;
        var categories = new Dictionary<string, (int Count, long Uncompressed, long Compressed)>(StringComparer.Ordinal);
        var abis = new Dictionary<string, (int Count, long Size)>(StringComparer.Ordinal);
        var entries = new List<EntryInfo>(zip.Entries.Count);

        long totalUncompressed = 0;
        long totalCompressed = 0;
        int dexCount = 0;

        foreach (ZipArchiveEntry entry in zip.Entries)
        {
            string name = entry.FullName;
            long size = entry.Length;
            long compressed = entry.CompressedLength;
            totalUncompressed += size;
            totalCompressed += compressed;

            string category = Categorize(name);
            (int count, long uncompressed, long compressedSum) = categories.TryGetValue(category, out var existing)
                ? existing
                : (0, 0, 0);
            categories[category] = (count + 1, uncompressed + size, compressedSum + compressed);

            if (name.StartsWith("lib/", StringComparison.Ordinal))
            {
                int slash = name.IndexOf('/', 4);
                string abi = slash > 4 ? name[4..slash] : "unknown";
                (int abiCount, long abiSize) = abis.TryGetValue(abi, out var abiEntry) ? abiEntry : (0, 0);
                abis[abi] = (abiCount + 1, abiSize + size);
                contents.NativeLibraryCount++;
                contents.NativeLibrarySize += size;
            }
            else if (name.StartsWith("res/", StringComparison.Ordinal))
            {
                contents.ResourceFileCount++;
                contents.ResourceFileSize += size;
            }
            else if (name.StartsWith("assets/", StringComparison.Ordinal))
            {
                contents.AssetFileCount++;
                contents.AssetFileSize += size;
            }
            else if (name.StartsWith("META-INF/", StringComparison.Ordinal))
            {
                if (name.EndsWith(".SF", StringComparison.OrdinalIgnoreCase)
                    || name.EndsWith(".RSA", StringComparison.OrdinalIgnoreCase)
                    || name.EndsWith(".DSA", StringComparison.OrdinalIgnoreCase)
                    || name.EndsWith(".EC", StringComparison.OrdinalIgnoreCase)
                    || name.Equals("META-INF/MANIFEST.MF", StringComparison.OrdinalIgnoreCase))
                {
                    contents.SignatureFileCount++;
                    contents.SignatureFileSize += size;
                }
            }
            else if (name.Equals("resources.arsc", StringComparison.OrdinalIgnoreCase))
            {
                contents.HasResourcesArsc = true;
                contents.ResourcesArscSize = size;
            }
            else if (IsDexName(name))
            {
                dexCount++;
                try
                {
                    using Stream dexStream = entry.Open();
                    DexFileInfo? dex = DexReader.Read(dexStream, name, size);
                    if (dex is not null)
                    {
                        contents.DexFiles.Add(dex);
                        contents.DexClassCount += dex.ClassCount;
                        contents.DexMethodCount += dex.MethodCount;
                        contents.DexFieldCount += dex.FieldCount;
                        contents.DexStringCount += dex.StringCount;
                    }
                }
                catch (Exception ex) when (ex is IOException or InvalidDataException)
                {
                    contents.DexFiles.Add(new DexFileInfo { Name = name, Size = size, Version = "?" });
                }
            }

            entries.Add(new EntryInfo
            {
                Path = name,
                Size = size,
                CompressedSize = compressed,
                Method = centralEntries.TryGetValue(name, out ZipCentralEntry? central)
                    ? central.MethodName
                    : compressed == size ? "Stored" : "Deflated",
                Modified = central?.ModifiedLocal is { } modified
                    ? new DateTimeOffset(DateTime.SpecifyKind(modified, DateTimeKind.Local))
                    : null,
                Crc32 = entry.Crc32,
            });
        }

        contents.EntryCount = zip.Entries.Count;
        contents.UncompressedSize = totalUncompressed;
        contents.CompressedSize = totalCompressed;
        contents.CentralDirectorySize = report.Zip.CentralDirectorySize;
        contents.ZipComment = report.Zip.Comment;
        contents.Entries.AddRange(entries.OrderBy(e => e.Path, StringComparer.OrdinalIgnoreCase));
        contents.LargestEntries.AddRange(entries.OrderByDescending(e => e.Size).Take(30));

        foreach (string category in CategoryOrder)
        {
            if (!categories.TryGetValue(category, out var value))
            {
                continue;
            }

            contents.Categories.Add(new ContentCategory
            {
                Name = category,
                FileCount = value.Count,
                UncompressedSize = value.Uncompressed,
                CompressedSize = value.Compressed,
                Share = totalUncompressed == 0 ? 0 : value.Uncompressed * 100.0 / totalUncompressed,
            });
        }

        foreach ((string abi, (int count, long size)) in abis.OrderBy(a => a.Key, StringComparer.Ordinal))
        {
            contents.Abis.Add(new AbiInfo { Name = abi, LibraryCount = count, Size = size });
        }

        _ = dexCount;
    }

    private static string Categorize(string name)
    {
        if (IsDexName(name))
        {
            return "DEX bytecode";
        }

        if (name.StartsWith("res/", StringComparison.Ordinal))
        {
            return "Resources";
        }

        if (name.StartsWith("lib/", StringComparison.Ordinal))
        {
            return "Native libraries";
        }

        if (name.StartsWith("assets/", StringComparison.Ordinal))
        {
            return "Assets";
        }

        if (name.StartsWith("META-INF/", StringComparison.Ordinal))
        {
            return "META-INF metadata";
        }

        if (name.Equals("resources.arsc", StringComparison.OrdinalIgnoreCase))
        {
            return "Resource table";
        }

        if (name.Equals("AndroidManifest.xml", StringComparison.OrdinalIgnoreCase))
        {
            return "Manifest";
        }

        return "Other";
    }

    private static bool IsDexName(string name)
    {
        if (!name.StartsWith("classes", StringComparison.Ordinal) || !name.EndsWith(".dex", StringComparison.Ordinal))
        {
            return false;
        }

        int index = "classes".Length;
        while (index < name.Length - 4 && char.IsAsciiDigit(name[index]))
        {
            index++;
        }

        return index == name.Length - 4;
    }

    private static (byte[]? Bytes, string? Path) LoadIcon(ZipArchive zip, ResourceTable? resources, ManifestInfo manifest)
    {
        var candidates = new List<string>();
        if (!string.IsNullOrWhiteSpace(manifest.IconPath))
        {
            candidates.Add(manifest.IconPath!);
        }

        if (manifest.IconResourceId != 0 && resources is not null)
        {
            candidates.AddRange(resources.GetStringVariants(manifest.IconResourceId).Select(v => v.Value));
        }

        if (manifest.RoundIconResourceId != 0 && resources is not null)
        {
            candidates.AddRange(resources.GetStringVariants(manifest.RoundIconResourceId).Select(v => v.Value));
        }

        var ranked = candidates
            .Where(c => !string.IsNullOrWhiteSpace(c))
            .Select(c => (Path: c, Rank: DensityRank(c)))
            .OrderByDescending(c => c.Rank)
            .Select(c => c.Path)
            .Distinct(StringComparer.Ordinal)
            .ToList();

        foreach (string candidate in ranked)
        {
            (byte[]? bytes, string? path) = TryLoadIconCandidate(zip, resources, candidate, 0);
            if (bytes is not null)
            {
                return (bytes, path);
            }
        }

        // Last resort: the largest launcher-like raster in the archive.
        var fallback = zip.Entries
            .Where(e => e.Length > 0
                        && e.FullName.StartsWith("res/", StringComparison.Ordinal)
                        && (e.FullName.Contains("ic_launcher", StringComparison.OrdinalIgnoreCase)
                            || e.FullName.Contains("app_icon", StringComparison.OrdinalIgnoreCase)
                            || e.FullName.Contains("/icon", StringComparison.OrdinalIgnoreCase))
                        && e.FullName.EndsWith(".png", StringComparison.OrdinalIgnoreCase))
            .OrderByDescending(e => e.Length)
            .FirstOrDefault();

        if (fallback is not null)
        {
            byte[]? bytes = SafeReadEntry(fallback, 8 * 1024 * 1024);
            if (bytes is not null && SniffImage(bytes) is "png" or "jpeg" or "gif" or "webp")
            {
                return (bytes, fallback.FullName);
            }
        }

        return (null, null);
    }

    private static (byte[]? Bytes, string? Path) TryLoadIconCandidate(
        ZipArchive zip,
        ResourceTable? resources,
        string candidate,
        int depth)
    {
        if (depth > 2)
        {
            return (null, null);
        }

        ZipArchiveEntry? entry = FindEntry(zip, candidate);
        if (entry is null)
        {
            return (null, null);
        }

        byte[]? bytes = SafeReadEntry(entry, 8 * 1024 * 1024);
        if (bytes is null)
        {
            return (null, null);
        }

        string kind = SniffImage(bytes);
        if (kind is "png" or "jpeg" or "gif" or "webp")
        {
            return (bytes, entry.FullName);
        }

        if (kind != "xml" || resources is null)
        {
            return (null, null);
        }

        try
        {
            AxmlDocument document = AxmlParser.Parse(bytes);
            AxmlNode? root = document.Root;
            if (root is null)
            {
                return (null, null);
            }

            foreach (string tag in new[] { "foreground", "background" })
            {
                foreach (AxmlNode node in root.Descendants(tag))
                {
                    AxmlAttribute? drawable = node.FindAttribute("drawable");
                    if (drawable is null || drawable.ValueType != ResValueType.Reference)
                    {
                        continue;
                    }

                    foreach ((string _, string value) in resources.GetStringVariants(drawable.Data))
                    {
                        (byte[]? nested, string? nestedPath) = TryLoadIconCandidate(zip, resources, value, depth + 1);
                        if (nested is not null)
                        {
                            return (nested, nestedPath);
                        }
                    }
                }
            }
        }
        catch (InvalidDataException)
        {
            return (null, null);
        }

        return (null, null);
    }

    private static int DensityRank(string path)
    {
        if (path.Contains("anydpi", StringComparison.OrdinalIgnoreCase))
        {
            return 1;
        }

        if (path.Contains("xxxhdpi", StringComparison.OrdinalIgnoreCase))
        {
            return 640;
        }

        if (path.Contains("xxhdpi", StringComparison.OrdinalIgnoreCase))
        {
            return 480;
        }

        if (path.Contains("xhdpi", StringComparison.OrdinalIgnoreCase))
        {
            return 320;
        }

        if (path.Contains("hdpi", StringComparison.OrdinalIgnoreCase))
        {
            return 240;
        }

        if (path.Contains("mdpi", StringComparison.OrdinalIgnoreCase))
        {
            return 160;
        }

        if (path.Contains("ldpi", StringComparison.OrdinalIgnoreCase))
        {
            return 120;
        }

        return 0;
    }

    private static string SniffImage(byte[] bytes)
    {
        if (bytes.Length >= 8
            && bytes[0] == 0x89 && bytes[1] == 0x50 && bytes[2] == 0x4E && bytes[3] == 0x47)
        {
            return "png";
        }

        if (bytes.Length >= 3 && bytes[0] == 0xFF && bytes[1] == 0xD8 && bytes[2] == 0xFF)
        {
            return "jpeg";
        }

        if (bytes.Length >= 6 && bytes[0] == 'G' && bytes[1] == 'I' && bytes[2] == 'F')
        {
            return "gif";
        }

        if (bytes.Length >= 12
            && bytes[0] == 'R' && bytes[1] == 'I' && bytes[2] == 'F' && bytes[3] == 'F'
            && bytes[8] == 'W' && bytes[9] == 'E' && bytes[10] == 'B' && bytes[11] == 'P')
        {
            return "webp";
        }

        if (bytes.Length >= 8 && bytes[0] == 0x03 && bytes[1] == 0x00 && bytes[2] == 0x08 && bytes[3] == 0x00)
        {
            return "xml";
        }

        if (bytes.Length >= 5 && bytes[0] == '<' && bytes[1] == '?' && bytes[2] == 'x' && bytes[3] == 'm' && bytes[4] == 'l')
        {
            return "xml";
        }

        return "unknown";
    }

    private static ZipArchiveEntry? FindEntry(ZipArchive zip, string name)
    {
        ZipArchiveEntry? entry = zip.GetEntry(name);
        if (entry is not null)
        {
            return entry;
        }

        return zip.Entries.FirstOrDefault(e => string.Equals(e.FullName, name, StringComparison.OrdinalIgnoreCase));
    }

    private static byte[]? SafeReadEntry(ZipArchiveEntry entry, int limit)
    {
        try
        {
            using Stream stream = entry.Open();
            using var memory = new MemoryStream();
            var buffer = new byte[128 * 1024];
            int total = 0;
            int read;
            while ((read = stream.Read(buffer, 0, buffer.Length)) > 0)
            {
                total += read;
                if (total > limit)
                {
                    return null;
                }

                memory.Write(buffer, 0, read);
            }

            return memory.ToArray();
        }
        catch (Exception ex) when (ex is IOException or InvalidDataException)
        {
            return null;
        }
    }

    private static byte[] ReadEntryBytes(ZipArchiveEntry entry, int limit)
    {
        byte[]? bytes = SafeReadEntry(entry, limit);
        if (bytes is null)
        {
            throw new InvalidDataException($"Entry {entry.FullName} exceeds the supported size limit or cannot be read.");
        }

        return bytes;
    }

    private static void BuildIssues(ApkReport report, ResourceTable? resources)
    {
        ManifestInfo manifest = report.Manifest;
        SignatureInfo signature = report.Signature;

        if (report.FileSize == 0)
        {
            report.Issues.Add(new Issue(IssueSeverity.Critical, "Empty file", "The APK has no content."));
        }

        if (manifest.Debuggable == true)
        {
            report.Issues.Add(new Issue(
                IssueSeverity.Critical,
                "Application is debuggable",
                "android:debuggable is true. A debuggable build allows attaching a debugger and exposing internal data; it is not suitable for distribution."));
        }

        if (manifest.TestOnly == true)
        {
            report.Issues.Add(new Issue(IssueSeverity.Warning, "Test only build", "android:testOnly is true, so the package cannot be installed through normal channels."));
        }

        if (!report.Signature.Schemes.Any(s => s.Present))
        {
            report.Issues.Add(new Issue(
                IssueSeverity.Critical,
                "APK is not signed",
                "No JAR signature, APK Signature Scheme v2 or v3 block was found. Android will refuse to install this package."));
        }
        else if (report.Signature.Status == "Signature invalid")
        {
            report.Issues.Add(new Issue(
                IssueSeverity.Critical,
                "Signature verification failed",
                report.Signature.Error ?? "The signing data does not match the contents of the file."));
        }
        else if (report.Signature.Status == "Verified (v1 only)")
        {
            report.Issues.Add(new Issue(
                IssueSeverity.Warning,
                "Legacy v1 signature only",
                "Only JAR signing (v1) is present. Android 11 and later require at least APK Signature Scheme v2, and v1 does not protect the ZIP structure."));
        }

        if (manifest.MinSdk is null)
        {
            report.Issues.Add(new Issue(IssueSeverity.Warning, "No minimum SDK declared", "The manifest does not declare uses-sdk minSdkVersion."));
        }

        if (manifest.TargetSdk is null)
        {
            report.Issues.Add(new Issue(IssueSeverity.Warning, "No target SDK declared", "Applications without targetSdkVersion run in a compatibility mode on current Android versions."));
        }
        else if (manifest.TargetSdk < 33)
        {
            report.Issues.Add(new Issue(
                IssueSeverity.Warning,
                "Low target SDK",
                $"targetSdkVersion is {manifest.TargetSdk}. Google Play requires a recent target API level, and current Android releases apply compatibility behavior below API 33."));
        }

        int exportedWithoutPermission = manifest.Components.Count(c =>
            c.Kind is not "Provider"
            && c.Exported == "true"
            && string.IsNullOrWhiteSpace(c.Permission));
        if (exportedWithoutPermission > 0)
        {
            report.Issues.Add(new Issue(
                IssueSeverity.Warning,
                "Exported components without a permission",
                $"{exportedWithoutPermission} activities, services or receivers are exported without android:permission. Any application on the device can start them."));
        }

        int missingExported = manifest.Components.Count(c => c.ExportedIsDefault);
        if (missingExported > 0 && manifest.TargetSdk >= 31)
        {
            report.Issues.Add(new Issue(
                IssueSeverity.Warning,
                "Explicit android:exported is missing",
                $"{missingExported} components rely on the default exported value. Android 12 and later require an explicit android:exported attribute when the component declares an intent filter."));
        }

        if (manifest.UsesCleartextTraffic == true)
        {
            report.Issues.Add(new Issue(
                IssueSeverity.Warning,
                "Cleartext traffic permitted",
                "android:usesCleartextTraffic is true, so the application may send HTTP traffic without transport encryption."));
        }

        if (manifest.ExtractNativeLibs == true)
        {
            report.Issues.Add(new Issue(
                IssueSeverity.Info,
                "Native libraries are extracted at install time",
                "android:extractNativeLibs is true, which increases installed size compared with loading libraries directly from the APK."));
        }

        if (manifest.AllowBackup == true && manifest.Debuggable == true)
        {
            report.Issues.Add(new Issue(
                IssueSeverity.Warning,
                "Backup enabled on a debuggable build",
                "allowBackup and debuggable are both enabled, which permits extracting application data through ADB."));
        }

        if (!string.IsNullOrWhiteSpace(manifest.SharedUserId))
        {
            report.Issues.Add(new Issue(
                IssueSeverity.Warning,
                "Shared user ID declared",
                $"android:sharedUserId is set to {manifest.SharedUserId}. The attribute is deprecated and couples the package to other applications signed with the same key."));
        }

        foreach (CertificateInfo certificate in signature.Certificates)
        {
            if (certificate.IsExpired)
            {
                report.Issues.Add(new Issue(
                    IssueSeverity.Warning,
                    "Signing certificate has expired",
                    $"{certificate.Subject} expired on {certificate.NotAfter:yyyy-MM-dd}. Expiry does not invalidate an installed application, but new signatures should use a current certificate."));
            }
            else if (certificate.IsNotYetValid)
            {
                report.Issues.Add(new Issue(
                    IssueSeverity.Warning,
                    "Signing certificate is not yet valid",
                    $"{certificate.Subject} becomes valid on {certificate.NotBefore:yyyy-MM-dd}."));
            }
        }

        if (manifest.Permissions.Count == 0)
        {
            report.Issues.Add(new Issue(IssueSeverity.Info, "No permissions requested", "The manifest declares no uses-permission entries."));
        }
        else
        {
            int dangerous = manifest.DangerousPermissionCount;
            if (dangerous > 0)
            {
                report.Issues.Add(new Issue(
                    IssueSeverity.Info,
                    "Dangerous permissions requested",
                    $"{dangerous} of {manifest.Permissions.Count} declared permissions are runtime or special access permissions."));
            }
        }

        foreach (DexFileInfo dex in report.Contents.DexFiles)
        {
            if (dex.MethodCount >= 65536)
            {
                report.Issues.Add(new Issue(
                    IssueSeverity.Warning,
                    "DEX method limit exceeded",
                    $"{dex.Name} declares {dex.MethodCount} methods, which exceeds the 65,536 reference limit of a single DEX file."));
            }
        }

        if (report.Contents.Abis.Count == 0 && report.Contents.NativeLibraryCount == 0)
        {
            report.Issues.Add(new Issue(IssueSeverity.Info, "No native libraries", "The APK contains no lib/<abi> directories, so it relies on the Android runtime for all code."));
        }

        foreach (EntryInfo entry in report.Contents.Entries)
        {
            if (entry.Path.Contains("../", StringComparison.Ordinal) || entry.Path.StartsWith('/') || entry.Path.StartsWith('\\'))
            {
                report.Issues.Add(new Issue(
                    IssueSeverity.Critical,
                    "Unsafe ZIP entry path",
                    $"Entry '{entry.Path}' uses a path that escapes the extraction directory. Installing or unpacking this file may overwrite arbitrary files."));
                break;
            }
        }

        _ = resources;
    }
}
