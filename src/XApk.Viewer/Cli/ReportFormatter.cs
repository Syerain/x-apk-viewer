using System.Text;
using System.Text.Json;
using System.Text.Json.Serialization;
using XApkViewer.Models;

namespace XApkViewer.Cli;

/// <summary>Renders the analysis result as aligned plain text or structured JSON.</summary>
internal static class ReportFormatter
{
    private const int LabelWidth = 26;

    public static string ToText(ApkReport report)
    {
        var sb = new StringBuilder(16 * 1024);
        sb.AppendLine($"{AppInfo.Name} {AppInfo.VersionText}");
        sb.AppendLine($"Generated {report.AnalyzedAt:yyyy-MM-dd HH:mm:ss} in {report.Duration.TotalMilliseconds:0} ms");
        sb.AppendLine();

        Section(sb, "File");
        Row(sb, "Name", report.FileName);
        Row(sb, "Path", report.FilePath);
        Row(sb, "Size", $"{report.FileSize:N0} bytes ({Format.Size(report.FileSize)})");
        Row(sb, "Modified", report.FileModified.ToString("yyyy-MM-dd HH:mm:ss"));
        Row(sb, "MD5", report.Md5);
        Row(sb, "SHA-1", report.Sha1);
        Row(sb, "SHA-256", report.Sha256);

        Section(sb, "Application");
        Row(sb, "Label", Text(report.Manifest.Label));
        if (!string.IsNullOrWhiteSpace(report.Manifest.LabelRaw) && report.Manifest.LabelRaw != report.Manifest.Label)
        {
            Row(sb, "Label (raw)", report.Manifest.LabelRaw);
        }

        Row(sb, "Package", Text(report.Manifest.PackageName));
        Row(sb, "Version name", Text(report.Manifest.VersionName));
        Row(sb, "Version code", report.Manifest.VersionCode);
        if (report.Manifest.VersionCodeMajor > 0)
        {
            Row(sb, "Version code major", report.Manifest.VersionCodeMajor);
        }

        Row(sb, "Install location", Text(report.Manifest.InstallLocation));
        Row(sb, "Shared user ID", Text(report.Manifest.SharedUserId));
        Row(sb, "Split name", Text(report.Manifest.Split));
        Row(sb, "Config for split", Text(report.Manifest.ConfigForSplit));
        Row(sb, "Feature split", report.Manifest.IsFeatureSplit ? "yes" : "no");
        Row(sb, "Icon", Text(report.IconEntryPath ?? report.Manifest.IconPath));
        Row(sb, "Round icon", Text(report.Manifest.RoundIconPath));

        Section(sb, "SDK");
        Row(sb, "Minimum SDK", DescribeApi(report.Manifest.MinSdk, report.Manifest.MinSdkCodename));
        Row(sb, "Target SDK", DescribeApi(report.Manifest.TargetSdk, report.Manifest.TargetSdkCodename));
        Row(sb, "Maximum SDK", report.Manifest.MaxSdk?.ToString() ?? "not set");
        Row(sb, "Compile SDK", Text(report.Manifest.CompileSdkVersion));
        Row(sb, "Compile SDK codename", Text(report.Manifest.CompileSdkCodename));
        Row(sb, "Platform build version", Text(report.Manifest.PlatformBuildVersionName));
        Row(sb, "Platform build API", Text(report.Manifest.PlatformBuildVersionCode));

        Section(sb, "Application flags");
        Row(sb, "Debuggable", Bool(report.Manifest.Debuggable));
        Row(sb, "Allow backup", Bool(report.Manifest.AllowBackup));
        Row(sb, "Test only", Bool(report.Manifest.TestOnly));
        Row(sb, "Extract native libraries", Bool(report.Manifest.ExtractNativeLibs));
        Row(sb, "Supports RTL", Bool(report.Manifest.SupportsRtl));
        Row(sb, "Cleartext traffic", Bool(report.Manifest.UsesCleartextTraffic));
        Row(sb, "Legacy external storage", Bool(report.Manifest.RequestLegacyExternalStorage));
        Row(sb, "Hardware accelerated", Bool(report.Manifest.HardwareAccelerated));
        Row(sb, "Large heap", Bool(report.Manifest.LargeHeap));
        Row(sb, "Theme", Text(report.Manifest.Theme));
        Row(sb, "Process", Text(report.Manifest.Process));
        Row(sb, "Backup agent", Text(report.Manifest.BackupAgent));
        Row(sb, "Network security config", Text(report.Manifest.NetworkSecurityConfig));
        Row(sb, "Component factory", Text(report.Manifest.AppComponentFactory));

        Section(sb, $"Permissions ({report.Manifest.Permissions.Count})");
        if (report.Manifest.Permissions.Count == 0)
        {
            sb.AppendLine("  none");
        }
        else
        {
            int nameWidth = Math.Min(72, report.Manifest.Permissions.Max(p => p.Name.Length) + 2);
            sb.Append("  ").Append("Permission".PadRight(nameWidth))
              .Append("Protection".PadRight(13))
              .Append("Group".PadRight(22))
              .AppendLine("Max SDK");
            foreach (PermissionInfo permission in report.Manifest.Permissions)
            {
                sb.Append("  ").Append(permission.Name.PadRight(nameWidth))
                  .Append(permission.Protection.PadRight(13))
                  .Append(permission.Group.PadRight(22))
                  .AppendLine(Text(permission.MaxSdk));
            }
        }

        if (report.Manifest.PermissionDefinitions.Count > 0)
        {
            Section(sb, "Declared permissions");
            foreach (PermissionInfo definition in report.Manifest.PermissionDefinitions)
            {
                sb.Append("  ").Append(definition.Name).Append("  [").Append(definition.Protection).AppendLine("]");
            }
        }

        Section(sb, $"Components ({report.Manifest.Components.Count})");
        Row(sb, "Activities", report.Manifest.ActivityCount);
        Row(sb, "Services", report.Manifest.ServiceCount);
        Row(sb, "Receivers", report.Manifest.ReceiverCount);
        Row(sb, "Providers", report.Manifest.ProviderCount);
        Row(sb, "Launcher entries", report.Manifest.LauncherCount);
        sb.AppendLine();

        if (report.Manifest.Components.Count > 0)
        {
            int kindWidth = 15;
            int nameWidth = Math.Min(62, report.Manifest.Components.Max(c => c.Name.Length) + 2);
            sb.Append("  ").Append("Kind".PadRight(kindWidth))
              .Append("Exported".PadRight(10))
              .Append("Component".PadRight(nameWidth))
              .AppendLine("Permission");
            foreach (ComponentInfo component in report.Manifest.Components)
            {
                string exported = component.Exported + (component.ExportedIsDefault ? " (d)" : string.Empty);
                sb.Append("  ").Append(component.Kind.PadRight(kindWidth))
                  .Append(exported.PadRight(10))
                  .Append(component.Name.PadRight(nameWidth))
                  .AppendLine(Text(component.Permission));
            }

            List<ComponentInfo> launchers = report.Manifest.Components.Where(c => c.IsLauncher).ToList();
            if (launchers.Count > 0)
            {
                sb.AppendLine();
                sb.AppendLine("  Launcher activities:");
                foreach (ComponentInfo launcher in launchers)
                {
                    sb.Append("    ").AppendLine(launcher.Name);
                }
            }
        }

        Section(sb, $"Features ({report.Manifest.Features.Count})");
        if (report.Manifest.Features.Count == 0)
        {
            sb.AppendLine("  none declared");
        }
        else
        {
            foreach (FeatureInfo feature in report.Manifest.Features)
            {
                sb.Append("  ").Append(feature.Name.PadRight(52))
                  .Append("required=").Append(feature.Required.PadRight(7));
                if (!string.IsNullOrWhiteSpace(feature.GlEsVersion))
                {
                    sb.Append("OpenGL ES ").Append(feature.GlEsVersion);
                }

                sb.AppendLine();
            }
        }

        if (report.Manifest.Libraries.Count > 0)
        {
            Section(sb, $"Libraries ({report.Manifest.Libraries.Count})");
            foreach (LibraryInfo library in report.Manifest.Libraries)
            {
                sb.Append("  ").Append(library.Name.PadRight(52))
                  .Append(library.IsNative ? "native" : "java")
                  .Append(library.Required ? ", required" : ", optional")
                  .AppendLine();
            }
        }

        Section(sb, "Native code and screens");
        Row(sb, "ABIs", report.Contents.AbiSummary);
        Row(sb, "Native libraries", $"{report.Contents.NativeLibraryCount} files, {Format.Size(report.Contents.NativeLibrarySize)}");
        foreach (AbiInfo abi in report.Contents.Abis)
        {
            Row(sb, "  " + abi.Name, $"{abi.LibraryCount} libraries, {Format.Size(abi.Size)}");
        }

        foreach (Field field in report.Manifest.ScreenAttributes)
        {
            Row(sb, field.Name, field.Value);
        }

        Section(sb, "Signature");
        Row(sb, "Status", report.Signature.Status);
        Row(sb, "Verified", report.Signature.Verified ? "yes" : "no");
        Row(sb, "Schemes", report.Signature.SchemeSummary.Length == 0 ? "none" : report.Signature.SchemeSummary);
        Row(sb, "Signing block", report.Signature.SigningBlockPresent
            ? $"{report.Signature.SigningBlockSize:N0} bytes at offset {report.Signature.SigningBlockOffset:N0}"
            : "not present");
        Row(sb, "Signing block entries", Text(report.Signature.SigningBlockPairs));
        Row(sb, "v1 manifest entries", report.Signature.V1ManifestEntries == 0
            ? "none"
            : $"{report.Signature.V1VerifiedEntries} verified, {report.Signature.V1FailedEntries} failed");
        if (report.Signature.V1Present)
        {
            Row(sb, "v1 signature (PKCS#7)", report.Signature.V1SignatureVerified == true
                ? "verified"
                : report.Signature.V1SignatureVerified == false ? "failed: " + report.Signature.V1SignatureError : "not checked");
        }
        Row(sb, "v4 sidecar (.idsig)", report.Signature.V4Present ? "present" : "not present");
        if (!string.IsNullOrWhiteSpace(report.Signature.Error))
        {
            Row(sb, "Error", report.Signature.Error);
        }

        if (report.Signature.Schemes.Count > 0)
        {
            sb.AppendLine();
            sb.Append("  ").Append("Scheme".PadRight(30))
              .Append("Present".PadRight(9))
              .Append("Verified".PadRight(10))
              .Append("Digest".PadRight(22))
              .AppendLine("Signature");
            foreach (SignatureSchemeInfo scheme in report.Signature.Schemes)
            {
                sb.Append("  ").Append(scheme.Name.PadRight(30))
                  .Append((scheme.Present ? "yes" : "no").PadRight(9))
                  .Append((scheme.Verified ? "yes" : "no").PadRight(10))
                  .Append(scheme.DigestAlgorithm.PadRight(22))
                  .AppendLine(scheme.SignatureAlgorithm);
                if (!string.IsNullOrWhiteSpace(scheme.Error))
                {
                    sb.Append("    ").AppendLine(scheme.Error);
                }
            }
        }

        foreach (CertificateInfo certificate in report.Signature.Certificates)
        {
            sb.AppendLine();
            sb.AppendLine("  Certificate");
            Row(sb, "  Subject", certificate.Subject, LabelWidth + 2);
            Row(sb, "  Issuer", certificate.Issuer, LabelWidth + 2);
            Row(sb, "  Serial", certificate.SerialNumber, LabelWidth + 2);
            Row(sb, "  Validity", certificate.ValidityText
                                  + (certificate.IsExpired ? "  [expired]" : certificate.IsNotYetValid ? "  [not yet valid]" : string.Empty), LabelWidth + 2);
            Row(sb, "  Public key", $"{certificate.PublicKeyAlgorithm} {certificate.PublicKeySize} bit", LabelWidth + 2);
            Row(sb, "  Signature algorithm", certificate.SignatureAlgorithm, LabelWidth + 2);
            Row(sb, "  Self signed", certificate.IsSelfSigned ? "yes" : "no", LabelWidth + 2);
            Row(sb, "  SHA-1", certificate.Sha1, LabelWidth + 2);
            Row(sb, "  SHA-256", certificate.Sha256, LabelWidth + 2);
            Row(sb, "  Schemes", certificate.Schemes, LabelWidth + 2);
        }

        Section(sb, "Contents");
        Row(sb, "ZIP entries", report.Contents.EntryCount.ToString("N0"));
        Row(sb, "Uncompressed", $"{report.Contents.UncompressedSize:N0} bytes ({Format.Size(report.Contents.UncompressedSize)})");
        Row(sb, "Compressed", $"{report.Contents.CompressedSize:N0} bytes ({Format.Size(report.Contents.CompressedSize)})");
        double ratio = report.Contents.UncompressedSize == 0
            ? 0
            : report.Contents.CompressedSize * 100.0 / report.Contents.UncompressedSize;
        Row(sb, "Compressed ratio", $"{ratio:0.0} %");
        Row(sb, "Central directory", $"{report.Contents.CentralDirectorySize:N0} bytes");
        Row(sb, "ZIP comment", Text(report.Contents.ZipComment));

        if (report.Contents.Categories.Count > 0)
        {
            sb.AppendLine();
            sb.Append("  ").Append("Category".PadRight(24))
              .Append("Files".PadLeft(8))
              .Append("Uncompressed".PadLeft(16))
              .Append("Share".PadLeft(9))
              .AppendLine();
            foreach (ContentCategory category in report.Contents.Categories)
            {
                sb.Append("  ").Append(category.Name.PadRight(24))
                  .Append(category.FileCount.ToString("N0").PadLeft(8))
                  .Append(Format.Size(category.UncompressedSize).PadLeft(16))
                  .Append(category.ShareText.PadLeft(9))
                  .AppendLine();
            }
        }

        if (report.Contents.DexFiles.Count > 0)
        {
            Section(sb, "DEX files");
            Row(sb, "Total classes", report.Contents.DexClassCount.ToString("N0"));
            Row(sb, "Total methods", report.Contents.DexMethodCount.ToString("N0"));
            Row(sb, "Total fields", report.Contents.DexFieldCount.ToString("N0"));
            Row(sb, "Total strings", report.Contents.DexStringCount.ToString("N0"));
            sb.AppendLine();
            foreach (DexFileInfo dex in report.Contents.DexFiles)
            {
                sb.Append("  ").Append(dex.Name.PadRight(24))
                  .Append(("v" + dex.Version).PadRight(8))
                  .Append($"{dex.ClassCount:N0} classes".PadRight(16))
                  .Append($"{dex.MethodCount:N0} methods".PadRight(18))
                  .Append(Format.Size(dex.Size))
                  .AppendLine();
            }
        }

        if (report.Contents.LargestEntries.Count > 0)
        {
            Section(sb, "Largest files");
            foreach (EntryInfo entry in report.Contents.LargestEntries.Take(20))
            {
                sb.Append("  ").Append(Format.Size(entry.Size).PadLeft(12)).Append("  ").AppendLine(entry.Path);
            }
        }

        Section(sb, "Resource table");
        Row(sb, "Present", report.Resources.Present ? "yes" : "no");
        Row(sb, "Packages", report.Resources.PackageNames.Length == 0 ? "none" : report.Resources.PackageNames);
        Row(sb, "Types", report.Resources.TypeCount.ToString("N0"));
        Row(sb, "Entries", report.Resources.EntryCount.ToString("N0"));
        Row(sb, "Configurations", report.Resources.ConfigCount.ToString("N0"));

        Section(sb, "ZIP");
        Row(sb, "ZIP64", report.Zip.IsZip64 ? "yes" : "no");
        Row(sb, "Central directory offset", report.Zip.CentralDirectoryOffset.ToString("N0"));
        Row(sb, "Central directory size", report.Zip.CentralDirectorySize.ToString("N0"));
        Row(sb, "End of central directory", report.Zip.EndOfCentralDirectoryOffset.ToString("N0"));
        Row(sb, "Comment", Text(report.Zip.Comment));

        Section(sb, $"Issues ({report.Issues.Count})");
        if (report.Issues.Count == 0)
        {
            sb.AppendLine("  none");
        }
        else
        {
            foreach (Issue issue in report.Issues)
            {
                sb.Append("  [").Append(issue.SeverityText).Append("] ").AppendLine(issue.Title);
                if (!string.IsNullOrWhiteSpace(issue.Detail))
                {
                    sb.Append("    ").AppendLine(issue.Detail);
                }
            }
        }

        return sb.ToString();
    }

    public static string ToJson(ApkReport report, bool includeFiles)
    {
        var payload = new
        {
            tool = new
            {
                name = AppInfo.Name,
                version = AppInfo.VersionName,
                versionCode = AppInfo.VersionCode,
            },
            generatedAt = report.AnalyzedAt,
            analysisDurationMs = (long)report.Duration.TotalMilliseconds,
            file = new
            {
                name = report.FileName,
                path = report.FilePath,
                size = report.FileSize,
                sizeText = Format.Size(report.FileSize),
                modified = report.FileModified,
                md5 = report.Md5,
                sha1 = report.Sha1,
                sha256 = report.Sha256,
            },
            zip = new
            {
                entryCount = report.Zip.EntryCount,
                centralDirectoryOffset = report.Zip.CentralDirectoryOffset,
                centralDirectorySize = report.Zip.CentralDirectorySize,
                endOfCentralDirectoryOffset = report.Zip.EndOfCentralDirectoryOffset,
                zip64 = report.Zip.IsZip64,
                comment = report.Zip.Comment,
            },
            manifest = new
            {
                package = report.Manifest.PackageName,
                label = report.Manifest.Label,
                labelRaw = report.Manifest.LabelRaw,
                versionName = report.Manifest.VersionName,
                versionCode = report.Manifest.VersionCode,
                versionCodeMajor = report.Manifest.VersionCodeMajor,
                minSdk = report.Manifest.MinSdk,
                targetSdk = report.Manifest.TargetSdk,
                maxSdk = report.Manifest.MaxSdk,
                minSdkCodename = report.Manifest.MinSdkCodename,
                targetSdkCodename = report.Manifest.TargetSdkCodename,
                compileSdk = report.Manifest.CompileSdkVersion,
                compileSdkCodename = report.Manifest.CompileSdkCodename,
                platformBuildVersionCode = report.Manifest.PlatformBuildVersionCode,
                platformBuildVersionName = report.Manifest.PlatformBuildVersionName,
                installLocation = report.Manifest.InstallLocation,
                sharedUserId = report.Manifest.SharedUserId,
                split = report.Manifest.Split,
                configForSplit = report.Manifest.ConfigForSplit,
                isFeatureSplit = report.Manifest.IsFeatureSplit,
                icon = report.IconEntryPath ?? report.Manifest.IconPath,
                iconRaw = report.Manifest.IconRaw,
                roundIcon = report.Manifest.RoundIconPath,
                debuggable = report.Manifest.Debuggable,
                allowBackup = report.Manifest.AllowBackup,
                testOnly = report.Manifest.TestOnly,
                extractNativeLibs = report.Manifest.ExtractNativeLibs,
                supportsRtl = report.Manifest.SupportsRtl,
                usesCleartextTraffic = report.Manifest.UsesCleartextTraffic,
                requestLegacyExternalStorage = report.Manifest.RequestLegacyExternalStorage,
                hardwareAccelerated = report.Manifest.HardwareAccelerated,
                largeHeap = report.Manifest.LargeHeap,
                theme = report.Manifest.Theme,
                process = report.Manifest.Process,
                networkSecurityConfig = report.Manifest.NetworkSecurityConfig,
                appComponentFactory = report.Manifest.AppComponentFactory,
                counts = new
                {
                    activities = report.Manifest.ActivityCount,
                    services = report.Manifest.ServiceCount,
                    receivers = report.Manifest.ReceiverCount,
                    providers = report.Manifest.ProviderCount,
                    launchers = report.Manifest.LauncherCount,
                    permissions = report.Manifest.Permissions.Count,
                },
                rootAttributes = report.Manifest.RootAttributes.Select(ToJsonField),
                sdkAttributes = report.Manifest.SdkAttributes.Select(ToJsonField),
                applicationAttributes = report.Manifest.ApplicationAttributes.Select(ToJsonField),
                screenAttributes = report.Manifest.ScreenAttributes.Select(ToJsonField),
                permissions = report.Manifest.Permissions.Select(p => new
                {
                    name = p.Name,
                    p.Protection,
                    p.Group,
                    p.MaxSdk,
                    p.Note,
                }),
                permissionDefinitions = report.Manifest.PermissionDefinitions.Select(p => new
                {
                    name = p.Name,
                    p.Protection,
                    p.Group,
                }),
                features = report.Manifest.Features.Select(f => new
                {
                    name = f.Name,
                    required = f.Required,
                    f.Version,
                    f.GlEsVersion,
                }),
                components = report.Manifest.Components.Select(c => new
                {
                    kind = c.Kind,
                    name = c.Name,
                    exported = c.Exported,
                    exportedIsDefault = c.ExportedIsDefault,
                    enabled = c.Enabled,
                    permission = c.Permission,
                    launchMode = c.LaunchMode,
                    process = c.Process,
                    targetActivity = c.TargetActivity,
                    authorities = c.Authorities,
                    isLauncher = c.IsLauncher,
                    intentFilters = c.IntentFilters.Select(f => new
                    {
                        actions = f.Actions,
                        categories = f.Categories,
                        schemes = f.DataSchemes,
                        mimeTypes = f.MimeTypes,
                        f.Priority,
                        f.AutoVerify,
                    }),
                }),
                libraries = report.Manifest.Libraries.Select(l => new
                {
                    name = l.Name,
                    required = l.Required,
                    native = l.IsNative,
                }),
                metadata = report.Manifest.MetaData.Select(ToJsonField),
            },
            signature = new
            {
                status = report.Signature.Status,
                verified = report.Signature.Verified,
                error = report.Signature.Error,
                summary = report.Signature.SchemeSummary,
                signingBlock = new
                {
                    present = report.Signature.SigningBlockPresent,
                    offset = report.Signature.SigningBlockOffset,
                    size = report.Signature.SigningBlockSize,
                    entries = report.Signature.SigningBlockPairs,
                },
                v1 = new
                {
                    present = report.Signature.V1Present,
                    signatureVerified = report.Signature.V1SignatureVerified,
                    signatureError = report.Signature.V1SignatureError,
                    digestAlgorithm = report.Signature.V1DigestAlgorithm,
                    signatureAlgorithm = report.Signature.V1SignatureAlgorithm,
                    manifestVerified = report.Signature.V1ManifestVerified,
                    verifiedEntries = report.Signature.V1VerifiedEntries,
                    failedEntries = report.Signature.V1FailedEntries,
                    totalEntries = report.Signature.V1ManifestEntries,
                    signatureFile = report.Signature.V1SignatureFile,
                    signatureFileDigestVerified = report.Signature.V1SignatureFileDigest,
                },
                v2 = SchemeJson(report.Signature, 2),
                v3 = SchemeJson(report.Signature, 3),
                v31 = report.Signature.Schemes.Where(s => s.Name.Contains("v3.1", StringComparison.Ordinal)).Select(SchemeJson).FirstOrDefault(),
                v4 = new
                {
                    present = report.Signature.V4Present,
                },
                schemes = report.Signature.Schemes.Select(SchemeJson),
                certificates = report.Signature.Certificates.Select(c => new
                {
                    subject = c.Subject,
                    issuer = c.Issuer,
                    serialNumber = c.SerialNumber,
                    notBefore = c.NotBefore,
                    notAfter = c.NotAfter,
                    publicKeyAlgorithm = c.PublicKeyAlgorithm,
                    publicKeySize = c.PublicKeySize,
                    signatureAlgorithm = c.SignatureAlgorithm,
                    sha1 = c.Sha1,
                    sha256 = c.Sha256,
                    schemes = c.Schemes,
                    selfSigned = c.IsSelfSigned,
                    expired = c.IsExpired,
                }),
                details = report.Signature.Details.Select(ToJsonField),
            },
            contents = new
            {
                entryCount = report.Contents.EntryCount,
                uncompressedSize = report.Contents.UncompressedSize,
                compressedSize = report.Contents.CompressedSize,
                compressedRatio = report.Contents.UncompressedSize == 0
                    ? 0
                    : Math.Round(report.Contents.CompressedSize * 100.0 / report.Contents.UncompressedSize, 1),
                centralDirectorySize = report.Contents.CentralDirectorySize,
                zipComment = report.Contents.ZipComment,
                nativeLibraries = new
                {
                    count = report.Contents.NativeLibraryCount,
                    size = report.Contents.NativeLibrarySize,
                },
                resourceFiles = new
                {
                    count = report.Contents.ResourceFileCount,
                    size = report.Contents.ResourceFileSize,
                    arscPresent = report.Contents.HasResourcesArsc,
                    arscSize = report.Contents.ResourcesArscSize,
                },
                assetFiles = new
                {
                    count = report.Contents.AssetFileCount,
                    size = report.Contents.AssetFileSize,
                },
                signatureFiles = new
                {
                    count = report.Contents.SignatureFileCount,
                    size = report.Contents.SignatureFileSize,
                },
                categories = report.Contents.Categories.Select(c => new
                {
                    name = c.Name,
                    files = c.FileCount,
                    uncompressedSize = c.UncompressedSize,
                    compressedSize = c.CompressedSize,
                    share = Math.Round(c.Share, 2),
                }),
                abis = report.Contents.Abis.Select(a => new
                {
                    name = a.Name,
                    libraries = a.LibraryCount,
                    size = a.Size,
                }),
                dex = report.Contents.DexFiles.Select(d => new
                {
                    name = d.Name,
                    version = d.Version,
                    size = d.Size,
                    classes = d.ClassCount,
                    methods = d.MethodCount,
                    fields = d.FieldCount,
                    strings = d.StringCount,
                }),
                dexTotals = new
                {
                    files = report.Contents.DexFiles.Count,
                    classes = report.Contents.DexClassCount,
                    methods = report.Contents.DexMethodCount,
                    fields = report.Contents.DexFieldCount,
                    strings = report.Contents.DexStringCount,
                },
                largestFiles = report.Contents.LargestEntries.Select(e => new
                {
                    path = e.Path,
                    size = e.Size,
                    compressedSize = e.CompressedSize,
                }),
                files = includeFiles
                    ? report.Contents.Entries.Select(e => new
                    {
                        path = e.Path,
                        size = e.Size,
                        compressedSize = e.CompressedSize,
                        method = e.Method,
                        crc32 = e.Crc32,
                        modified = e.Modified,
                    })
                    : null,
            },
            resources = new
            {
                present = report.Resources.Present,
                packages = report.Resources.PackageNames,
                typeCount = report.Resources.TypeCount,
                entryCount = report.Resources.EntryCount,
                configCount = report.Resources.ConfigCount,
            },
            issues = report.Issues.Select(i => new
            {
                severity = i.SeverityText,
                title = i.Title,
                detail = i.Detail,
            }),
        };

        var serializerOptions = new JsonSerializerOptions
        {
            WriteIndented = true,
            DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull,
            Encoder = System.Text.Encodings.Web.JavaScriptEncoder.UnsafeRelaxedJsonEscaping,
        };

        return JsonSerializer.Serialize(payload, serializerOptions);
    }

    private static object SchemeJson(SignatureInfo signature, int version) =>
        signature.Schemes
            .Where(s => s.SchemeVersion == version && (version != 3 || !s.Name.Contains("v3.1", StringComparison.Ordinal)))
            .Select(SchemeJson)
            .FirstOrDefault() ?? new object();

    private static object SchemeJson(SignatureSchemeInfo scheme) => new
    {
        name = scheme.Name,
        schemeVersion = scheme.SchemeVersion,
        present = scheme.Present,
        verified = scheme.Verified,
        digestAlgorithm = scheme.DigestAlgorithm,
        signatureAlgorithm = scheme.SignatureAlgorithm,
        minSdk = scheme.MinSdk,
        maxSdk = scheme.MaxSdk,
        blockSize = scheme.BlockSize,
        error = scheme.Error,
    };

    private static object ToJsonField(Field field) => new
    {
        name = field.Name,
        value = field.Value,
        note = field.Note,
    };

    private static void Section(StringBuilder sb, string title)
    {
        sb.AppendLine();
        sb.AppendLine(title);
        sb.AppendLine(new string('-', Math.Min(78, Math.Max(title.Length, 16))));
    }

    private static void Row(StringBuilder sb, string name, object? value, int width = LabelWidth)
    {
        string text = value switch
        {
            null => "not set",
            bool boolean => boolean ? "yes" : "no",
            string s when string.IsNullOrWhiteSpace(s) => "not set",
            _ => value.ToString() ?? "not set",
        };

        sb.Append("  ").Append(name.PadRight(width)).AppendLine(text);
    }

    private static string Text(string? value) => string.IsNullOrWhiteSpace(value) ? "not set" : value;

    private static string Bool(bool? value) => value is null ? "not set" : value.Value ? "yes" : "no";

    private static string DescribeApi(int? api, string? codename)
    {
        if (api is null)
        {
            return codename is null ? "not set" : codename + " (unrecognized codename)";
        }

        string text = ApiLevels.Describe(api.Value);
        return codename is null ? text : $"{text}  [{codename}]";
    }
}
