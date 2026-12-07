using System.ComponentModel;
using System.Runtime.CompilerServices;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using XApkViewer.Localization;
using XApkViewer.Models;

namespace XApkViewer.ViewModels;

public sealed class CardModel
{
    public string Title { get; set; } = string.Empty;

    public string? Subtitle { get; set; }

    public List<Field> Fields { get; set; } = new();
}

public sealed class MainViewModel : INotifyPropertyChanged
{
    private ApkReport? _report;
    private bool _isBusy;
    private string _busyStage = string.Empty;
    private string _statusText = string.Empty;
    private string _errorMessage = string.Empty;
    private string _errorDetail = string.Empty;
    private ImageSource? _iconImage;
    private List<CardModel> _summaryCards = new();
    private List<Field> _quickFacts = new();
    private List<PermissionInfo> _permissions = new();
    private List<ComponentInfo> _components = new();
    private List<FeatureInfo> _features = new();
    private List<LibraryInfo> _libraries = new();
    private List<Field> _compatibilityFields = new();
    private List<SignatureSchemeInfo> _schemes = new();
    private List<CertificateInfo> _certificates = new();
    private List<Field> _signatureDetails = new();
    private List<ContentCategory> _categories = new();
    private List<DexFileInfo> _dexFiles = new();
    private List<EntryInfo> _largestFiles = new();
    private List<EntryInfo> _files = new();
    private List<Issue> _issues = new();
    private string _manifestXml = string.Empty;

    public event PropertyChangedEventHandler? PropertyChanged;

    private static string L(string key) => S.L(key);

    public ApkReport? Report
    {
        get => _report;
        private set
        {
            _report = value;
            OnPropertyChanged();
            OnPropertyChanged(nameof(HasReport));
            OnPropertyChanged(nameof(ShowEmptyState));
            OnPropertyChanged(nameof(IdentityLabel));
            OnPropertyChanged(nameof(IdentityPackage));
            OnPropertyChanged(nameof(IdentityVersion));
            OnPropertyChanged(nameof(SignatureStatus));
            OnPropertyChanged(nameof(SignatureStatusTone));
            OnPropertyChanged(nameof(SignatureSummaryText));
            OnPropertyChanged(nameof(SignatureSchemesText));
            OnPropertyChanged(nameof(SignatureCertificateText));
            OnPropertyChanged(nameof(CountsText));
            OnPropertyChanged(nameof(WindowTitle));
        }
    }

    public bool HasReport => _report is not null;

    public bool IsBusy
    {
        get => _isBusy;
        private set
        {
            _isBusy = value;
            OnPropertyChanged();
            OnPropertyChanged(nameof(ShowEmptyState));
        }
    }

    public string BusyStage
    {
        get => _busyStage;
        private set
        {
            _busyStage = value;
            OnPropertyChanged();
        }
    }

    public string StatusText
    {
        get => _statusText;
        private set
        {
            _statusText = value;
            OnPropertyChanged();
        }
    }

    public string ErrorMessage
    {
        get => _errorMessage;
        private set
        {
            _errorMessage = value;
            OnPropertyChanged();
            OnPropertyChanged(nameof(HasError));
            OnPropertyChanged(nameof(ShowEmptyState));
        }
    }

    public string ErrorDetail
    {
        get => _errorDetail;
        private set
        {
            _errorDetail = value;
            OnPropertyChanged();
        }
    }

    public bool HasError => !string.IsNullOrEmpty(_errorMessage);

    public bool ShowEmptyState => !HasReport && !IsBusy && !HasError;

    public ImageSource? IconImage
    {
        get => _iconImage;
        private set
        {
            _iconImage = value;
            OnPropertyChanged();
            OnPropertyChanged(nameof(HasIconImage));
        }
    }

    public bool HasIconImage => _iconImage is not null;

    public string IdentityLabel => _report?.DisplayName ?? AppInfo.Name;

    public string IdentityPackage => _report?.Manifest.PackageName is { Length: > 0 } package
        ? package
        : _report is null ? L("S.Sidebar.NoFile") : L("S.Sidebar.PackageUnreadable");

    public string IdentityVersion => _report is null
        ? L("S.App.Tagline")
        : $"{L("S.Sidebar.Version")} {_report.VersionText}";

    public string SignatureStatus => _report?.Signature.Status ?? L("S.Sidebar.NoFileLoaded");

    /// <summary>
    /// Presentation tone for the signature badge: ok, warn or bad. Bound to the
    /// colour converters so a theme change can repaint without re-parsing text.
    /// </summary>
    public string SignatureStatusTone => _report?.Signature.Status switch
    {
        "Verified" => "ok",
        "Verified (v1 only)" => "warn",
        _ => "bad",
    };

    public string SignatureSummaryText
    {
        get
        {
            if (_report is null)
            {
                return L("S.Sig.SummaryEmpty");
            }

            return _report.Signature.Status switch
            {
                "Verified" => L("S.Sig.SummaryVerified"),
                "Verified (v1 only)" => L("S.Sig.SummaryV1Only"),
                "Not signed" => L("S.Sig.SummaryNotSigned"),
                "Signature invalid" => L("S.Sig.SummaryInvalid"),
                _ => L("S.Sig.SummaryUnknown"),
            };
        }
    }

    public string SignatureSchemesText => _report is null || _report.Signature.SchemeSummary.Length == 0
        ? L("S.Value.None")
        : _report.Signature.SchemeSummary;

    public string SignatureCertificateText => _report?.Signature.Certificates.FirstOrDefault()?.Subject
                                              ?? L("S.Value.NotAvailable");

    public bool HasNoPermissions => HasReport && Permissions.Count == 0;

    public bool HasNoComponents => HasReport && Components.Count == 0;

    public bool HasNoIssues => HasReport && Issues.Count == 0;

    public bool HasNoCertificates => HasReport && Certificates.Count == 0;

    public bool HasNoFeatures => HasReport && Features.Count == 0;

    public bool HasNoLibraries => HasReport && Libraries.Count == 0;

    public string CountsText
    {
        get
        {
            if (_report is null)
            {
                return string.Empty;
            }

            ManifestInfo manifest = _report.Manifest;
            return S.F("S.Status.Counts", manifest.Components.Count, manifest.Permissions.Count, _report.Contents.EntryCount);
        }
    }

    public string WindowTitle => _report is null
        ? $"{AppInfo.Name} {AppInfo.VersionName}"
        : $"{_report.DisplayName} - {AppInfo.Name} {AppInfo.VersionName}";

    public string VersionText => AppInfo.VersionText;

    public List<CardModel> SummaryCards
    {
        get => _summaryCards;
        private set
        {
            _summaryCards = value;
            OnPropertyChanged();
        }
    }

    public List<Field> QuickFacts
    {
        get => _quickFacts;
        private set
        {
            _quickFacts = value;
            OnPropertyChanged();
        }
    }

    public List<PermissionInfo> Permissions
    {
        get => _permissions;
        private set
        {
            _permissions = value;
            OnPropertyChanged();
        }
    }

    public List<ComponentInfo> Components
    {
        get => _components;
        private set
        {
            _components = value;
            OnPropertyChanged();
        }
    }

    public List<FeatureInfo> Features
    {
        get => _features;
        private set
        {
            _features = value;
            OnPropertyChanged();
        }
    }

    public List<LibraryInfo> Libraries
    {
        get => _libraries;
        private set
        {
            _libraries = value;
            OnPropertyChanged();
        }
    }

    public List<Field> CompatibilityFields
    {
        get => _compatibilityFields;
        private set
        {
            _compatibilityFields = value;
            OnPropertyChanged();
        }
    }

    public List<SignatureSchemeInfo> Schemes
    {
        get => _schemes;
        private set
        {
            _schemes = value;
            OnPropertyChanged();
        }
    }

    public List<CertificateInfo> Certificates
    {
        get => _certificates;
        private set
        {
            _certificates = value;
            OnPropertyChanged();
        }
    }

    public List<Field> SignatureDetails
    {
        get => _signatureDetails;
        private set
        {
            _signatureDetails = value;
            OnPropertyChanged();
        }
    }

    public List<ContentCategory> Categories
    {
        get => _categories;
        private set
        {
            _categories = value;
            OnPropertyChanged();
        }
    }

    public List<DexFileInfo> DexFiles
    {
        get => _dexFiles;
        private set
        {
            _dexFiles = value;
            OnPropertyChanged();
        }
    }

    public List<EntryInfo> LargestFiles
    {
        get => _largestFiles;
        private set
        {
            _largestFiles = value;
            OnPropertyChanged();
        }
    }

    public List<EntryInfo> Files
    {
        get => _files;
        private set
        {
            _files = value;
            OnPropertyChanged();
        }
    }

    public List<Issue> Issues
    {
        get => _issues;
        private set
        {
            _issues = value;
            OnPropertyChanged();
        }
    }

    public string ManifestXml
    {
        get => _manifestXml;
        private set
        {
            _manifestXml = value;
            OnPropertyChanged();
        }
    }

    public void SetBusy(string stage)
    {
        IsBusy = true;
        BusyStage = stage;
        StatusText = stage;
        ErrorMessage = string.Empty;
        ErrorDetail = string.Empty;
    }

    public void SetStage(string stage)
    {
        BusyStage = stage;
        StatusText = stage;
    }

    public void SetStatusMessage(string message) => StatusText = message;

    public void SetError(string message, string detail)
    {
        IsBusy = false;
        BusyStage = string.Empty;
        ErrorMessage = message;
        ErrorDetail = detail;
        StatusText = L("S.Status.Failed");
    }

    public void ClearError()
    {
        ErrorMessage = string.Empty;
        ErrorDetail = string.Empty;
    }

    public void ApplyReport(ApkReport report)
    {
        Report = report;
        IsBusy = false;
        BusyStage = string.Empty;
        ErrorMessage = string.Empty;
        ErrorDetail = string.Empty;

        IconImage = DecodeIcon(report.IconBytes);
        QuickFacts = BuildQuickFacts(report);
        SummaryCards = BuildCards(report);
        Permissions = report.Manifest.Permissions.ToList();
        Components = report.Manifest.Components.ToList();
        Features = report.Manifest.Features.ToList();
        Libraries = report.Manifest.Libraries.ToList();
        CompatibilityFields = BuildCompatibilityFields(report);
        Schemes = report.Signature.Schemes.ToList();
        Certificates = report.Signature.Certificates.ToList();
        SignatureDetails = BuildSignatureDetails(report);
        Categories = report.Contents.Categories.ToList();
        DexFiles = report.Contents.DexFiles.ToList();
        LargestFiles = report.Contents.LargestEntries.ToList();
        Files = report.Contents.Entries.ToList();
        Issues = report.Issues.ToList();
        ManifestXml = report.Manifest.ManifestXml ?? "The manifest could not be decoded.";

        OnPropertyChanged(nameof(HasNoPermissions));
        OnPropertyChanged(nameof(HasNoComponents));
        OnPropertyChanged(nameof(HasNoIssues));
        OnPropertyChanged(nameof(HasNoCertificates));
        OnPropertyChanged(nameof(HasNoFeatures));
        OnPropertyChanged(nameof(HasNoLibraries));

        StatusText = S.F("S.Status.Loaded", report.FileName, report.Contents.EntryCount, report.Duration.TotalMilliseconds);
    }

    private static ImageSource? DecodeIcon(byte[]? bytes)
    {
        if (bytes is null || bytes.Length == 0)
        {
            return null;
        }

        try
        {
            using var stream = new MemoryStream(bytes);
            var image = new BitmapImage();
            image.BeginInit();
            image.CacheOption = BitmapCacheOption.OnLoad;
            image.CreateOptions = BitmapCreateOptions.PreservePixelFormat;
            image.StreamSource = stream;
            image.EndInit();
            image.Freeze();
            return image;
        }
        catch (Exception ex) when (ex is NotSupportedException or ArgumentException or FileFormatException
                                       or System.Runtime.InteropServices.COMException)
        {
            return null;
        }
    }

    private static List<Field> BuildQuickFacts(ApkReport report)
    {
        ManifestInfo manifest = report.Manifest;
        var facts = new List<Field>
        {
            new("File", report.FileName, null) { Mono = false },
            new("Size", $"{Format.Size(report.FileSize)}   ({report.FileSize:N0} bytes)"),
            new("Modified", report.FileModified.ToString("yyyy-MM-dd HH:mm")),
            new("Signature", report.Signature.Status),
            new("Signer", report.Signature.Certificates.FirstOrDefault()?.Subject ?? "no certificate"),
            new("Package", string.IsNullOrWhiteSpace(manifest.PackageName) ? "not set" : manifest.PackageName) { Mono = true },
            new("Min / target SDK", $"{DescribeApi(manifest.MinSdk)} / {DescribeApi(manifest.TargetSdk)}"),
            new("ABIs", report.Contents.AbiSummary),
            new("SHA-256", report.Sha256) { Mono = true },
        };

        return facts;
    }

    private static List<CardModel> BuildCards(ApkReport report)
    {
        ManifestInfo manifest = report.Manifest;
        SignatureInfo signature = report.Signature;
        ContentsView contents = new(report.Contents);

        var cards = new List<CardModel>
        {
            new()
            {
                Title = "Application",
                Fields = new List<Field>
                {
                    new("Label", Value(manifest.Label)),
                    new("Package", Value(manifest.PackageName)) { Mono = true },
                    new("Version name", Value(manifest.VersionName)),
                    new("Version code", manifest.VersionCodeMajor > 0
                        ? $"{manifest.VersionCode}  (major {manifest.VersionCodeMajor})"
                        : manifest.VersionCode.ToString()),
                    new("Install location", Value(manifest.InstallLocation)),
                    new("Shared user ID", Value(manifest.SharedUserId)),
                    new("Split", Value(manifest.Split)),
                    new("Feature split", manifest.IsFeatureSplit ? "yes" : "no"),
                    new("Process", Value(manifest.Process)),
                },
            },
            new()
            {
                Title = "SDK and compatibility",
                Fields = new List<Field>
                {
                    new("Minimum SDK", DescribeApi(manifest.MinSdk, manifest.MinSdkCodename)),
                    new("Target SDK", DescribeApi(manifest.TargetSdk, manifest.TargetSdkCodename)),
                    new("Maximum SDK", manifest.MaxSdk?.ToString() ?? "not set"),
                    new("Compile SDK", JoinNonEmpty(manifest.CompileSdkVersion, manifest.CompileSdkCodename)),
                    new("Platform build", JoinNonEmpty(manifest.PlatformBuildVersionName, manifest.PlatformBuildVersionCode)),
                    new("Native ABIs", contents.AbiSummary),
                    new("Screen declarations", manifest.ScreenAttributes.Count.ToString()),
                    new("Features", manifest.Features.Count.ToString()),
                    new("Libraries", manifest.Libraries.Count.ToString()),
                },
            },
            new()
            {
                Title = "Application flags",
                Fields = new List<Field>
                {
                    new("Debuggable", BoolText(manifest.Debuggable)),
                    new("Allow backup", BoolText(manifest.AllowBackup)),
                    new("Test only", BoolText(manifest.TestOnly)),
                    new("Extract native libs", BoolText(manifest.ExtractNativeLibs)),
                    new("Supports RTL", BoolText(manifest.SupportsRtl)),
                    new("Cleartext traffic", BoolText(manifest.UsesCleartextTraffic)),
                    new("Legacy external storage", BoolText(manifest.RequestLegacyExternalStorage)),
                    new("Hardware accelerated", BoolText(manifest.HardwareAccelerated)),
                    new("Large heap", BoolText(manifest.LargeHeap)),
                    new("Theme", Value(manifest.Theme)),
                    new("Network security config", Value(manifest.NetworkSecurityConfig)),
                    new("Backup agent", Value(manifest.BackupAgent)),
                    new("Component factory", Value(manifest.AppComponentFactory)),
                },
            },
            new()
            {
                Title = "Signature",
                Fields = new List<Field>
                {
                    new("Status", signature.Status),
                    new("Verified", signature.Verified ? "yes" : "no"),
                    new("Schemes", signature.SchemeSummary.Length == 0 ? "none" : signature.SchemeSummary),
                    new("Signing block", signature.SigningBlockPresent
                        ? $"{signature.SigningBlockSize:N0} bytes"
                        : "not present"),
                    new("Certificates", signature.Certificates.Count.ToString()),
                    new("Signer", signature.Certificates.FirstOrDefault()?.Subject ?? "not available"),
                    new("Certificate SHA-256", signature.Certificates.FirstOrDefault()?.Sha256 ?? "not available") { Mono = true },
                    new("Validity", signature.Certificates.FirstOrDefault()?.ValidityText ?? "not available"),
                    new("v1 signature", signature.V1Present
                        ? signature.V1SignatureVerified == true ? "verified" : "present"
                        : "not present"),
                },
            },
            new()
            {
                Title = "Contents",
                Fields = new List<Field>
                {
                    new("ZIP entries", report.Contents.EntryCount.ToString("N0")),
                    new("Uncompressed", $"{Format.Size(report.Contents.UncompressedSize)}  ({report.Contents.UncompressedSize:N0} bytes)"),
                    new("Compressed", $"{Format.Size(report.Contents.CompressedSize)}  ({report.Contents.CompressedSize:N0} bytes)"),
                    new("Compression ratio", $"{contents.Ratio:0.0} %"),
                    new("Central directory", $"{report.Contents.CentralDirectorySize:N0} bytes"),
                    new("Native libraries", $"{report.Contents.NativeLibraryCount:N0} files  ·  {Format.Size(report.Contents.NativeLibrarySize)}"),
                    new("Resource files", $"{report.Contents.ResourceFileCount:N0} files  ·  {Format.Size(report.Contents.ResourceFileSize)}"),
                    new("Asset files", $"{report.Contents.AssetFileCount:N0} files  ·  {Format.Size(report.Contents.AssetFileSize)}"),
                    new("ZIP comment", Value(report.Contents.ZipComment)),
                },
            },
            new()
            {
                Title = "DEX and resources",
                Fields = new List<Field>
                {
                    new("DEX files", report.Contents.DexFiles.Count.ToString()),
                    new("DEX classes", report.Contents.DexClassCount.ToString("N0")),
                    new("DEX methods", report.Contents.DexMethodCount.ToString("N0")),
                    new("DEX fields", report.Contents.DexFieldCount.ToString("N0")),
                    new("DEX strings", report.Contents.DexStringCount.ToString("N0")),
                    new("Resource packages", Value(report.Resources.PackageNames)),
                    new("Resource types", report.Resources.TypeCount.ToString("N0")),
                    new("Resource entries", report.Resources.EntryCount.ToString("N0")),
                    new("Resource configs", report.Resources.ConfigCount.ToString("N0")),
                    new("resources.arsc", Format.Size(report.Contents.ResourcesArscSize)),
                },
            },
            new()
            {
                Title = "Declared components",
                Fields = new List<Field>
                {
                    new("Activities", manifest.ActivityCount.ToString()),
                    new("Activity aliases", manifest.Components.Count(c => c.Kind == "Activity alias").ToString()),
                    new("Services", manifest.ServiceCount.ToString()),
                    new("Receivers", manifest.ReceiverCount.ToString()),
                    new("Providers", manifest.ProviderCount.ToString()),
                    new("Launcher entries", manifest.LauncherCount.ToString()),
                    new("Permissions", manifest.Permissions.Count.ToString()),
                    new("Dangerous permissions", manifest.DangerousPermissionCount.ToString()),
                    new("Permission definitions", manifest.PermissionDefinitions.Count.ToString()),
                    new("Meta-data entries", manifest.MetaData.Count.ToString()),
                },
            },
        };

        return cards;
    }

    private static List<Field> BuildCompatibilityFields(ApkReport report)
    {
        var fields = new List<Field>();
        foreach (Field field in report.Manifest.ScreenAttributes)
        {
            fields.Add(field);
        }

        return fields;
    }

    private static List<Field> BuildSignatureDetails(ApkReport report)
    {
        var fields = new List<Field>();
        foreach (SignatureSchemeInfo scheme in report.Signature.Schemes)
        {
            fields.Add(new Field(scheme.Name, scheme.Status,
                $"digest {scheme.DigestAlgorithm}; signature {scheme.SignatureAlgorithm}"
                + (scheme.Error is null ? string.Empty : "; " + scheme.Error)));
        }

        fields.AddRange(report.Signature.Details.Where(d => !report.Signature.Schemes.Any(s => s.Name == d.Name)));
        return fields;
    }

    private static string DescribeApi(int? api) => api is null ? "not set" : ApiLevels.Describe(api.Value);

    private static string DescribeApi(int? api, string? codename) =>
        api is null
            ? codename ?? "not set"
            : codename is null ? ApiLevels.Describe(api.Value) : $"{ApiLevels.Describe(api.Value)}  [{codename}]";

    private static string BoolText(bool? value) => value is null ? "not set" : value.Value ? "yes" : "no";

    private static string Value(string? value) => string.IsNullOrWhiteSpace(value) ? "not set" : value;

    private static string JoinNonEmpty(params string?[] values)
    {
        string[] present = values.Where(v => !string.IsNullOrWhiteSpace(v)).ToArray()!;
        return present.Length == 0 ? "not set" : string.Join("  ·  ", present);
    }

    private sealed class ContentsView
    {
        public ContentsView(ContentInfo contents)
        {
            AbiSummary = contents.AbiSummary;
            Ratio = contents.UncompressedSize == 0 ? 0 : contents.CompressedSize * 100.0 / contents.UncompressedSize;
        }

        public string AbiSummary { get; }

        public double Ratio { get; }
    }

    private void OnPropertyChanged([CallerMemberName] string? propertyName = null) =>
        PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(propertyName));
}
