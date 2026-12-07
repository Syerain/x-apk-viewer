namespace XApkViewer.Models;

public sealed class Field
{
    public Field()
    {
    }

    public Field(string name, string value, string? note = null)
    {
        Name = name;
        Value = value;
        Note = note;
    }

    public string Name { get; set; } = string.Empty;

    public string Value { get; set; } = string.Empty;

    public string? Note { get; set; }

    public bool Mono { get; set; }
}

public enum IssueSeverity
{
    Info,
    Warning,
    Critical,
}

public sealed class Issue
{
    public Issue()
    {
    }

    /// <summary>
    /// An issue is stored as localization keys plus format arguments, so the same
    /// analysis result can be rendered in any supported language.
    /// </summary>
    public Issue(IssueSeverity severity, string titleKey, string detailKey, params object?[] args)
    {
        Severity = severity;
        TitleKey = titleKey;
        DetailKey = detailKey;
        Args = args;
    }

    public IssueSeverity Severity { get; set; }

    public string TitleKey { get; set; } = string.Empty;

    public string DetailKey { get; set; } = string.Empty;

    public object?[] Args { get; set; } = Array.Empty<object?>();

    public string Title => Localization.S.L(TitleKey);

    public string Detail => Args.Length == 0
        ? Localization.S.L(DetailKey)
        : Localization.S.F(DetailKey, Args);

    public string SeverityText => Severity switch
    {
        IssueSeverity.Critical => Localization.S.L("S.Issues.Critical"),
        IssueSeverity.Warning => Localization.S.L("S.Issues.Warning"),
        _ => Localization.S.L("S.Issues.Info"),
    };
}

public sealed class PermissionInfo
{
    public string Name { get; set; } = string.Empty;

    public string Protection { get; set; } = "unknown";

    public string Group { get; set; } = "unknown";

    public string? MaxSdk { get; set; }

    public bool IsCustomDefinition { get; set; }

    public bool IsDangerous => string.Equals(Protection, "dangerous", StringComparison.OrdinalIgnoreCase)
                               || string.Equals(Protection, "special", StringComparison.OrdinalIgnoreCase);

    public string? Note { get; set; }

    public string ShortName => Name.StartsWith("android.permission.", StringComparison.Ordinal)
        ? Name["android.permission.".Length..]
        : Name;

    public string DangerousText => IsDangerous ? "yes" : string.Empty;
}

public sealed class FeatureInfo
{
    public string Name { get; set; } = string.Empty;

    public string Required { get; set; } = "true";

    public string? Version { get; set; }

    public string? GlEsVersion { get; set; }

    public string? Note { get; set; }
}

public sealed class IntentFilterInfo
{
    public List<string> Actions { get; } = new();

    public List<string> Categories { get; } = new();

    public List<string> DataSchemes { get; } = new();

    public List<string> MimeTypes { get; } = new();

    public int Priority { get; set; }

    public bool AutoVerify { get; set; }

    public string Summary
    {
        get
        {
            var parts = new List<string>();
            if (Actions.Count > 0)
            {
                parts.Add(string.Join(" | ", Actions));
            }

            if (DataSchemes.Count > 0)
            {
                parts.Add(string.Join(" | ", DataSchemes.Select(s => s + "://")));
            }

            if (MimeTypes.Count > 0)
            {
                parts.Add(string.Join(" | ", MimeTypes));
            }

            if (Categories.Count > 0)
            {
                parts.Add(string.Join(" | ", Categories));
            }

            return string.Join("  ·  ", parts);
        }
    }
}

public sealed class ComponentInfo
{
    public string Kind { get; set; } = string.Empty;

    public string Name { get; set; } = string.Empty;

    public string Exported { get; set; } = "false";

    public bool ExportedIsDefault { get; set; }

    public string Enabled { get; set; } = "true";

    public string? Permission { get; set; }

    public string? LaunchMode { get; set; }

    public string? Process { get; set; }

    public string? TargetActivity { get; set; }

    public string? Authorities { get; set; }

    public string? ScreenOrientation { get; set; }

    public List<IntentFilterInfo> IntentFilters { get; } = new();

    public bool IsLauncher { get; set; }

    public string FilterSummary => IntentFilters.Count == 0
        ? string.Empty
        : string.Join("   ‖   ", IntentFilters.Select(f => f.Summary));

    public string ShortName
    {
        get
        {
            int index = Name.LastIndexOf('.');
            return index >= 0 && index + 1 < Name.Length ? Name[(index + 1)..] : Name;
        }
    }
}

public sealed class LibraryInfo
{
    public string Name { get; set; } = string.Empty;

    public bool Required { get; set; }

    public bool IsNative { get; set; }

    public string? Version { get; set; }
}

public sealed class ManifestInfo
{
    public string PackageName { get; set; } = string.Empty;

    public long VersionCode { get; set; }

    public int VersionCodeMajor { get; set; }

    public string VersionName { get; set; } = string.Empty;

    public string? InstallLocation { get; set; }

    public string? SharedUserId { get; set; }

    public string? SharedUserLabel { get; set; }

    public string? CompileSdkVersion { get; set; }

    public string? CompileSdkCodename { get; set; }

    public string? PlatformBuildVersionCode { get; set; }

    public string? PlatformBuildVersionName { get; set; }

    public int? MinSdk { get; set; }

    public int? TargetSdk { get; set; }

    public int? MaxSdk { get; set; }

    public string? MinSdkCodename { get; set; }

    public string? TargetSdkCodename { get; set; }

    public string? Label { get; set; }

    public string? LabelRaw { get; set; }

    public string? IconRaw { get; set; }

    public string? IconPath { get; set; }

    public int IconResourceId { get; set; }

    public string? RoundIconRaw { get; set; }

    public string? RoundIconPath { get; set; }

    public int RoundIconResourceId { get; set; }

    public bool? Debuggable { get; set; }

    public bool? AllowBackup { get; set; }

    public bool? TestOnly { get; set; }

    public bool? ExtractNativeLibs { get; set; }

    public bool? SupportsRtl { get; set; }

    public bool? UsesCleartextTraffic { get; set; }

    public bool? RequestLegacyExternalStorage { get; set; }

    public bool? HardwareAccelerated { get; set; }

    public bool? LargeHeap { get; set; }

    public string? Theme { get; set; }

    public string? BackupAgent { get; set; }

    public string? NetworkSecurityConfig { get; set; }

    public string? AppComponentFactory { get; set; }

    public string? Process { get; set; }

    public string? Split { get; set; }

    public string? ConfigForSplit { get; set; }

    public string? RequiredSplitTypes { get; set; }

    public bool IsFeatureSplit { get; set; }

    public List<Field> RootAttributes { get; } = new();

    public List<Field> SdkAttributes { get; } = new();

    public List<Field> ApplicationAttributes { get; } = new();

    public List<Field> ScreenAttributes { get; } = new();

    public List<PermissionInfo> Permissions { get; } = new();

    public List<PermissionInfo> PermissionDefinitions { get; } = new();

    public List<FeatureInfo> Features { get; } = new();

    public List<ComponentInfo> Components { get; } = new();

    public List<LibraryInfo> Libraries { get; } = new();

    public List<Field> MetaData { get; } = new();

    public string? ManifestXml { get; set; }

    public int ActivityCount => Components.Count(c => c.Kind == "Activity" || c.Kind == "Activity alias");

    public int ServiceCount => Components.Count(c => c.Kind == "Service");

    public int ReceiverCount => Components.Count(c => c.Kind == "Receiver");

    public int ProviderCount => Components.Count(c => c.Kind == "Provider");

    public int LauncherCount => Components.Count(c => c.IsLauncher);

    public int DangerousPermissionCount => Permissions.Count(p => p.IsDangerous);

    public string ApiLevelText(int? api) => api is null ? "not set" : ApiLevels.Describe(api.Value);
}

public sealed class CertificateInfo
{
    public string Subject { get; set; } = string.Empty;

    public string Issuer { get; set; } = string.Empty;

    public string SerialNumber { get; set; } = string.Empty;

    public DateTimeOffset? NotBefore { get; set; }

    public DateTimeOffset? NotAfter { get; set; }

    public string PublicKeyAlgorithm { get; set; } = string.Empty;

    public int PublicKeySize { get; set; }

    public string SignatureAlgorithm { get; set; } = string.Empty;

    public string Sha1 { get; set; } = string.Empty;

    public string Sha256 { get; set; } = string.Empty;

    public string Schemes { get; set; } = string.Empty;

    public bool IsSelfSigned { get; set; }

    public bool IsExpired => NotAfter is not null && NotAfter < DateTimeOffset.Now;

    public bool IsNotYetValid => NotBefore is not null && NotBefore > DateTimeOffset.Now;

    public string ValidityText => NotBefore is null || NotAfter is null
        ? "unknown"
        : $"{NotBefore:yyyy-MM-dd} to {NotAfter:yyyy-MM-dd}";

    public string PublicKeyText => PublicKeySize > 0
        ? $"{PublicKeyAlgorithm} {PublicKeySize} bit"
        : PublicKeyAlgorithm;

    public string SelfSignedText => IsSelfSigned ? "self signed" : "issued by " + Issuer;
}

public sealed class SignatureSchemeInfo
{
    public int SchemeVersion { get; set; }

    public string Name { get; set; } = string.Empty;

    public bool Present { get; set; }

    public bool Verified { get; set; }

    public string DigestAlgorithm { get; set; } = string.Empty;

    public string SignatureAlgorithm { get; set; } = string.Empty;

    public int? MinSdk { get; set; }

    public int? MaxSdk { get; set; }

    public string? Error { get; set; }

    public long BlockSize { get; set; }

    public string Status => !Present ? "Not present" : Verified ? "Verified" : "Verification failed";

    public string SdkRangeText => MinSdk is null && MaxSdk is null
        ? string.Empty
        : $"{MinSdk?.ToString() ?? "*"} .. {(MaxSdk == int.MaxValue ? "*" : MaxSdk?.ToString() ?? "*")}";
}

public sealed class SignatureInfo
{
    public bool V1Present { get; set; }

    public bool V2Present { get; set; }

    public bool V3Present { get; set; }

    public bool V31Present { get; set; }

    public bool V4Present { get; set; }

    public bool? V1ManifestVerified { get; set; }

    public int V1VerifiedEntries { get; set; }

    public int V1FailedEntries { get; set; }

    public int V1ManifestEntries { get; set; }

    public int V1UncoveredEntries { get; set; }

    public List<SignatureSchemeInfo> Schemes { get; } = new();

    public List<CertificateInfo> Certificates { get; } = new();

    public bool Verified { get; set; }

    public string Status { get; set; } = "Unverified";

    public string? Error { get; set; }

    public string? V1SignatureFile { get; set; }

    public bool? V1SignatureFileDigest { get; set; }

    public bool? V1SignatureVerified { get; set; }

    public string? V1SignatureError { get; set; }

    public string? V1DigestAlgorithm { get; set; }

    public string? V1ManifestDigestAlgorithm { get; set; }

    public string? V1SignatureAlgorithm { get; set; }

    public List<Field> Details { get; } = new();

    public bool SigningBlockPresent { get; set; }

    public long SigningBlockOffset { get; set; }

    public long SigningBlockSize { get; set; }

    public string? SigningBlockPairs { get; set; }

    public string SchemeSummary => string.Join(", ", Schemes.Where(s => s.Present).Select(s => s.Name));
}

public sealed class DexFileInfo
{
    public string Name { get; set; } = string.Empty;

    public long Size { get; set; }

    public string Version { get; set; } = string.Empty;

    public int ClassCount { get; set; }

    public int MethodCount { get; set; }

    public int FieldCount { get; set; }

    public int StringCount { get; set; }
}

public sealed class AbiInfo
{
    public string Name { get; set; } = string.Empty;

    public int LibraryCount { get; set; }

    public long Size { get; set; }

    public string Display => $"{Name}  ({LibraryCount} libs, {Format.Size(Size)})";
}

public sealed class ContentCategory
{
    public string Name { get; set; } = string.Empty;

    public int FileCount { get; set; }

    public long UncompressedSize { get; set; }

    public long CompressedSize { get; set; }

    public double Share { get; set; }

    public string ShareText => Share <= 0 ? string.Empty : Share.ToString("0.0") + " %";

    public string SizeText => Format.Size(UncompressedSize);

    public string CompressedText => Format.Size(CompressedSize);
}

public sealed class EntryInfo
{
    public string Path { get; set; } = string.Empty;

    public long Size { get; set; }

    public long CompressedSize { get; set; }

    public string Method { get; set; } = string.Empty;

    public DateTimeOffset? Modified { get; set; }

    public uint Crc32 { get; set; }

    public string SizeText => Format.Size(Size);

    public string CompressedText => Format.Size(CompressedSize);

    public string RatioText => Size == 0 ? string.Empty : $"{CompressedSize * 100.0 / Size:0.0} %";

    public string ModifiedText => Modified?.ToString("yyyy-MM-dd HH:mm") ?? "not set";
}

public sealed class ContentInfo
{
    public int EntryCount { get; set; }

    public long UncompressedSize { get; set; }

    public long CompressedSize { get; set; }

    public string? ZipComment { get; set; }

    public long CentralDirectorySize { get; set; }

    public List<ContentCategory> Categories { get; } = new();

    public List<DexFileInfo> DexFiles { get; } = new();

    public int DexClassCount { get; set; }

    public int DexMethodCount { get; set; }

    public int DexFieldCount { get; set; }

    public int DexStringCount { get; set; }

    public List<AbiInfo> Abis { get; } = new();

    public List<EntryInfo> Entries { get; } = new();

    public List<EntryInfo> LargestEntries { get; } = new();

    public int NativeLibraryCount { get; set; }

    public long NativeLibrarySize { get; set; }

    public int ResourceFileCount { get; set; }

    public long ResourceFileSize { get; set; }

    public int AssetFileCount { get; set; }

    public long AssetFileSize { get; set; }

    public int SignatureFileCount { get; set; }

    public long SignatureFileSize { get; set; }

    public bool HasResourcesArsc { get; set; }

    public long ResourcesArscSize { get; set; }

    public string AbiSummary => Abis.Count == 0 ? "none" : string.Join(", ", Abis.Select(a => a.Name));
}

public sealed class ResourceInfo
{
    public bool Present { get; set; }

    public int PackageCount { get; set; }

    public int TypeCount { get; set; }

    public int EntryCount { get; set; }

    public int ConfigCount { get; set; }

    public string PackageNames { get; set; } = string.Empty;
}

public sealed class ZipInfo
{
    public int EntryCount { get; set; }

    public long CentralDirectoryOffset { get; set; }

    public long CentralDirectorySize { get; set; }

    public long EndOfCentralDirectoryOffset { get; set; }

    public string? Comment { get; set; }

    public bool IsZip64 { get; set; }
}

public sealed class ApkReport
{
    public string FilePath { get; set; } = string.Empty;

    public string FileName => System.IO.Path.GetFileName(FilePath);

    public long FileSize { get; set; }

    public DateTimeOffset FileModified { get; set; }

    public string Md5 { get; set; } = string.Empty;

    public string Sha1 { get; set; } = string.Empty;

    public string Sha256 { get; set; } = string.Empty;

    public DateTimeOffset AnalyzedAt { get; set; } = DateTimeOffset.Now;

    public TimeSpan Duration { get; set; }

    public ZipInfo Zip { get; set; } = new();

    public ManifestInfo Manifest { get; set; } = new();

    public SignatureInfo Signature { get; set; } = new();

    public ContentInfo Contents { get; set; } = new();

    public ResourceInfo Resources { get; set; } = new();

    public List<Issue> Issues { get; } = new();

    public byte[]? IconBytes { get; set; }

    public string? IconEntryPath { get; set; }

    public string DisplayName => string.IsNullOrWhiteSpace(Manifest.Label) ? FileName : Manifest.Label!;

    public string SizeText => Format.Size(FileSize);

    public string VersionText => string.IsNullOrWhiteSpace(Manifest.VersionName)
        ? $"versionCode {Manifest.VersionCode}"
        : $"{Manifest.VersionName}  ({Manifest.VersionCode})";
}

public static class ApiLevels
{
    private static readonly Dictionary<int, string> Names = new()
    {
        [1] = "Android 1.0",
        [2] = "Android 1.1",
        [3] = "Android 1.5 Cupcake",
        [4] = "Android 1.6 Donut",
        [5] = "Android 2.0 Eclair",
        [6] = "Android 2.0.1 Eclair",
        [7] = "Android 2.1 Eclair",
        [8] = "Android 2.2 Froyo",
        [9] = "Android 2.3 Gingerbread",
        [10] = "Android 2.3.3 Gingerbread",
        [11] = "Android 3.0 Honeycomb",
        [12] = "Android 3.1 Honeycomb",
        [13] = "Android 3.2 Honeycomb",
        [14] = "Android 4.0 Ice Cream Sandwich",
        [15] = "Android 4.0.3 Ice Cream Sandwich",
        [16] = "Android 4.1 Jelly Bean",
        [17] = "Android 4.2 Jelly Bean",
        [18] = "Android 4.3 Jelly Bean",
        [19] = "Android 4.4 KitKat",
        [20] = "Android 4.4W KitKat Wear",
        [21] = "Android 5.0 Lollipop",
        [22] = "Android 5.1 Lollipop",
        [23] = "Android 6.0 Marshmallow",
        [24] = "Android 7.0 Nougat",
        [25] = "Android 7.1 Nougat",
        [26] = "Android 8.0 Oreo",
        [27] = "Android 8.1 Oreo",
        [28] = "Android 9 Pie",
        [29] = "Android 10",
        [30] = "Android 11",
        [31] = "Android 12",
        [32] = "Android 12L",
        [33] = "Android 13",
        [34] = "Android 14",
        [35] = "Android 15",
        [36] = "Android 16",
    };

    private static readonly Dictionary<string, int> Codenames = new(StringComparer.OrdinalIgnoreCase)
    {
        ["Cupcake"] = 3,
        ["Donut"] = 4,
        ["Eclair"] = 5,
        ["Froyo"] = 8,
        ["Gingerbread"] = 9,
        ["Honeycomb"] = 11,
        ["IceCreamSandwich"] = 14,
        ["JellyBean"] = 16,
        ["KitKat"] = 19,
        ["Lollipop"] = 21,
        ["Marshmallow"] = 23,
        ["Nougat"] = 24,
        ["Oreo"] = 26,
        ["Pie"] = 28,
        ["Q"] = 29,
        ["R"] = 30,
        ["S"] = 31,
        ["Sv2"] = 32,
        ["Tiramisu"] = 33,
        ["UpsideDownCake"] = 34,
        ["VanillaIceCream"] = 35,
        ["Baklava"] = 36,
    };

    public static string Describe(int api) =>
        Names.TryGetValue(api, out string? name) ? $"API {api} ({name})" : $"API {api}";

    public static int? FromCodename(string? codename) =>
        codename is not null && Codenames.TryGetValue(codename, out int api) ? api : null;
}

public static class Format
{
    public static string Size(long bytes)
    {
        if (bytes < 0)
        {
            return "unknown";
        }

        string[] units = { "B", "KB", "MB", "GB", "TB" };
        double value = bytes;
        int unit = 0;
        while (value >= 1024 && unit < units.Length - 1)
        {
            value /= 1024;
            unit++;
        }

        return unit == 0
            ? $"{bytes} B"
            : $"{value.ToString(unit == 1 ? "0.0" : "0.00")} {units[unit]}";
    }

    public static string Count(long count) => count.ToString("N0");
}
