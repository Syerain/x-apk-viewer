using System.Globalization;
using XApkViewer.Localization;
using XApkViewer.Models;

namespace XApkViewer.Apk;

/// <summary>
/// Derives the observation list from the manifest, the contents and the signature
/// results. Every entry carries localization keys and format arguments so the same
/// report can be shown in any supported language.
/// </summary>
internal static class IssueBuilder
{
    public static void Build(ApkReport report)
    {
        ManifestInfo manifest = report.Manifest;
        SignatureInfo signature = report.Signature;

        if (report.FileSize == 0)
        {
            Add(report, IssueSeverity.Critical, "Empty");
        }

        if (manifest.Debuggable == true)
        {
            Add(report, IssueSeverity.Critical, "Debuggable");
        }

        if (manifest.TestOnly == true)
        {
            Add(report, IssueSeverity.Warning, "TestOnly");
        }

        if (!signature.Schemes.Any(s => s.Present))
        {
            Add(report, IssueSeverity.Critical, "NotSigned");
        }
        else if (signature.Status == "Signature invalid")
        {
            Add(report, IssueSeverity.Critical, "BadSignature", signature.Error ?? "signature mismatch");
        }
        else if (signature.Status == "Verified (v1 only)")
        {
            Add(report, IssueSeverity.Warning, "V1Only");
        }

        if (manifest.MinSdk is null)
        {
            Add(report, IssueSeverity.Warning, "NoMinSdk");
        }

        if (manifest.TargetSdk is null)
        {
            Add(report, IssueSeverity.Warning, "NoTargetSdk");
        }
        else if (manifest.TargetSdk < 33)
        {
            Add(report, IssueSeverity.Warning, "LowTargetSdk", manifest.TargetSdk);
        }

        int exportedWithoutPermission = manifest.Components.Count(c =>
            c.Kind is not "Provider"
            && c.Exported == "true"
            && string.IsNullOrWhiteSpace(c.Permission));
        if (exportedWithoutPermission > 0)
        {
            Add(report, IssueSeverity.Warning, "ExportedNoPermission", exportedWithoutPermission);
        }

        int missingExported = manifest.Components.Count(c => c.ExportedIsDefault);
        if (missingExported > 0 && manifest.TargetSdk >= 31)
        {
            Add(report, IssueSeverity.Warning, "MissingExported", missingExported);
        }

        if (manifest.UsesCleartextTraffic == true)
        {
            Add(report, IssueSeverity.Warning, "Cleartext");
        }

        if (manifest.ExtractNativeLibs == true)
        {
            Add(report, IssueSeverity.Info, "ExtractNative");
        }

        if (manifest.AllowBackup == true && manifest.Debuggable == true)
        {
            Add(report, IssueSeverity.Warning, "BackupDebug");
        }

        if (!string.IsNullOrWhiteSpace(manifest.SharedUserId))
        {
            Add(report, IssueSeverity.Warning, "SharedUserId", manifest.SharedUserId);
        }

        foreach (CertificateInfo certificate in signature.Certificates)
        {
            if (certificate.IsExpired)
            {
                Add(report, IssueSeverity.Warning, "CertExpired",
                    certificate.Subject,
                    certificate.NotAfter?.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture) ?? "-");
            }
            else if (certificate.IsNotYetValid)
            {
                Add(report, IssueSeverity.Warning, "CertNotYetValid",
                    certificate.Subject,
                    certificate.NotBefore?.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture) ?? "-");
            }
        }

        if (manifest.Permissions.Count == 0)
        {
            Add(report, IssueSeverity.Info, "NoPermissions");
        }
        else
        {
            int dangerous = manifest.DangerousPermissionCount;
            if (dangerous > 0)
            {
                Add(report, IssueSeverity.Info, "DangerousPermissions", dangerous, manifest.Permissions.Count);
            }
        }

        foreach (DexFileInfo dex in report.Contents.DexFiles)
        {
            if (dex.MethodCount >= 65536)
            {
                Add(report, IssueSeverity.Warning, "DexLimit", dex.Name, dex.MethodCount);
            }
        }

        if (report.Contents.Abis.Count == 0 && report.Contents.NativeLibraryCount == 0)
        {
            Add(report, IssueSeverity.Info, "NoNative");
        }

        foreach (EntryInfo entry in report.Contents.Entries)
        {
            if (entry.Path.Contains("../", StringComparison.Ordinal)
                || entry.Path.StartsWith('/')
                || entry.Path.StartsWith('\\'))
            {
                Add(report, IssueSeverity.Critical, "UnsafeZip", entry.Path);
                break;
            }
        }
    }

    public static void AddManifestError(ApkReport report, string message) =>
        report.Issues.Add(new Issue(
            IssueSeverity.Critical,
            "S.Issue.ManifestUndecodable.Title",
            "S.Issue.ManifestUndecodable.Detail",
            message));

    public static void AddNote(ApkReport report, string message) =>
        report.Issues.Add(new Issue(
            IssueSeverity.Info,
            "S.Issue.AnalysisNote.Title",
            "S.Issue.AnalysisNote.Detail",
            message));

    private static void Add(ApkReport report, IssueSeverity severity, string suffix, params object?[] args) =>
        report.Issues.Add(new Issue(
            severity,
            $"S.Issue.{suffix}.Title",
            $"S.Issue.{suffix}.Detail",
            args));
}
