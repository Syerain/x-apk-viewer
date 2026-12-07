$ErrorActionPreference = 'Stop'
$path = 'Q:\Dev\Projects\x-apk-viewer\src\XApk.Viewer\MainWindow.xaml'
$text = Get-Content $path -Raw

# Ordered: longer and more specific strings first so that prefixes do not collide.
$pairs = @(
    @('Header="Signature algorithm"', 'Header="{l:Tr S.Column.SignatureAlgorithm}"'),
    @('Header="Intent filters"', 'Header="{l:Tr S.Column.IntentFilters}"'),
    @('Header="Certificate signature algorithm"', 'Header="{l:Tr S.Cert.SignatureAlgorithm}"'),
    @('Text="Certificate signature algorithm"', 'Text="{l:Tr S.Cert.SignatureAlgorithm}"'),
    @('Text="SHA-256 fingerprint"', 'Text="{l:Tr S.Cert.Sha256}"'),
    @('Text="SHA-1 fingerprint"', 'Text="{l:Tr S.Cert.Sha1}"'),
    @('Text="Serial number"', 'Text="{l:Tr S.Cert.Serial}"'),
    @('Header="Screens and configuration declarations"', 'Header="{l:Tr S.Compat.Screens}"'),
    @('Text="Screen and configuration declarations"', 'Text="{l:Tr S.Compat.Screens}"'),
    @('Text="Declared features"', 'Text="{l:Tr S.Compat.Features}"'),
    @('Text="Native ABIs"', 'Text="{l:Tr S.Compat.NativeAbis}"'),
    @('Text="Signature schemes"', 'Text="{l:Tr S.Sig.Schemes}"'),
    @('Text="Verification details"', 'Text="{l:Tr S.Sig.Details}"'),
    @('Text="Size by category"', 'Text="{l:Tr S.Contents.Categories}"'),
    @('Text="Largest files"', 'Text="{l:Tr S.Contents.Largest}"'),
    @('Text="DEX files"', 'Text="{l:Tr S.Contents.DexFiles}"'),
    @('Text="Warnings and observations"', 'Text="{l:Tr S.Issues.Title}"'),
    @('Text="ZIP entries"', 'Text="{l:Tr S.Files.Title}"'),
    @('Text="AndroidManifest.xml"', 'Text="{l:Tr S.Manifest.Title}"'),
    @('Text="No permissions are declared in the manifest."', 'Text="{l:Tr S.Perm.Empty}"'),
    @('Text="No components are declared in the manifest."', 'Text="{l:Tr S.Comp.Empty}"'),
    @('Text="No signing certificate could be extracted from this file."', 'Text="{l:Tr S.Sig.NoCertificate}"'),
    @('Text="No warnings or observations were generated for this file."', 'Text="{l:Tr S.Issues.Empty}"'),
    @('Text="Decoded from the binary XML format. Resource references appear as 0x identifiers."', 'Text="{l:Tr S.Manifest.Hint}"'),
    @('Text="Derived from the manifest, the contents and the signature results. These are informational and do not modify the file."', 'Text="{l:Tr S.Issues.Hint}"'),
    @('Text="Open a package with the button below, drag one onto this window, pass a path on the command line, or use Explorer''s Open with menu."', 'Text="{l:Tr S.Empty.Hint}"'),
    @('Text="Read only: the APK is never modified, and no files are extracted to disk."', 'Text="{l:Tr S.Empty.ReadOnly}"'),
    @('Text="Drop an APK here"', 'Text="{l:Tr S.Empty.Title}"'),
    @('Text="Drop to inspect"', 'Text="{l:Tr S.Busy.Dropping}"'),
    @('Text="Reading package"', 'Text="{l:Tr S.Busy.Title}"'),
    @('Text="The file could not be opened"', 'Text="{l:Tr S.Error.Title}"'),
    @('Text="Signature verification"', 'Text="{l:Tr S.Sidebar.SignatureVerification}"'),
    @('ToolTip="Open an APK file (Ctrl+O)"', 'ToolTip="{l:Tr S.Tip.Open}"'),
    @('ToolTip="Save a text or JSON report (Ctrl+E)"', 'ToolTip="{l:Tr S.Tip.Export}"'),
    @('ToolTip="Copy the key metadata to the clipboard"', 'ToolTip="{l:Tr S.Tip.CopySummary}"'),
    @('Content="Open an APK..."', 'Content="{l:Tr S.Btn.OpenApk}"'),
    @('Content="Open APK..."', 'Content="{l:Tr S.Btn.OpenApk}"'),
    @('Content="Open another APK..."', 'Content="{l:Tr S.Btn.OpenAnother}"'),
    @('Content="Open..."', 'Content="{l:Tr S.Btn.Open}"'),
    @('Content="Export report..."', 'Content="{l:Tr S.Btn.Export}"'),
    @('Content="Copy summary"', 'Content="{l:Tr S.Btn.CopySummary}"'),
    @('Content="Copy SHA-256"', 'Content="{l:Tr S.Btn.CopySha256}"'),
    @('Content="Copy manifest"', 'Content="{l:Tr S.Btn.CopyManifest}"'),
    @('Content="Add to Open with menu"', 'Content="{l:Tr S.Btn.Register}"'),
    @('Content="Dismiss"', 'Content="{l:Tr S.Btn.Dismiss}"'),
    @('Content="All components"', 'Content="{l:Tr S.Comp.All}"'),
    @('Header="Overview"', 'Header="{l:Tr S.Tab.Overview}"'),
    @('Header="Permissions"', 'Header="{l:Tr S.Tab.Permissions}"'),
    @('Header="Components"', 'Header="{l:Tr S.Tab.Components}"'),
    @('Header="Compatibility"', 'Header="{l:Tr S.Tab.Compatibility}"'),
    @('Header="Signature"', 'Header="{l:Tr S.Tab.Signature}"'),
    @('Header="Contents"', 'Header="{l:Tr S.Tab.Contents}"'),
    @('Header="Files"', 'Header="{l:Tr S.Tab.Files}"'),
    @('Header="Manifest"', 'Header="{l:Tr S.Tab.Manifest}"'),
    @('Header="Issues"', 'Header="{l:Tr S.Tab.Issues}"'),
    @('Text="Permissions"', 'Text="{l:Tr S.Perm.Title}"'),
    @('Text="Components"', 'Text="{l:Tr S.Comp.Title}"'),
    @('Text="Certificates"', 'Text="{l:Tr S.Sig.Certificates}"'),
    @('Text="Filter"', 'Text="{l:Tr S.Common.Filter}"'),
    @('Text="Issuer"', 'Text="{l:Tr S.Cert.Issuer}"'),
    @('Text="Validity"', 'Text="{l:Tr S.Field.Validity}"'),
    @('Text="Public key"', 'Text="{l:Tr S.Cert.PublicKey}"'),
    @('Text="Libraries"', 'Text="{l:Tr S.Compat.Libraries}"'),
    @('Header="Permission"', 'Header="{l:Tr S.Column.Permission}"'),
    @('Header="Protection"', 'Header="{l:Tr S.Column.Protection}"'),
    @('Header="Group"', 'Header="{l:Tr S.Column.Group}"'),
    @('Header="Dangerous"', 'Header="{l:Tr S.Column.Dangerous}"'),
    @('Header="Max SDK"', 'Header="{l:Tr S.Column.MaxSdk}"'),
    @('Header="Note"', 'Header="{l:Tr S.Column.Note}"'),
    @('Header="Kind"', 'Header="{l:Tr S.Column.Kind}"'),
    @('Header="Component"', 'Header="{l:Tr S.Column.Component}"'),
    @('Header="Exported"', 'Header="{l:Tr S.Column.Exported}"'),
    @('Header="Launch"', 'Header="{l:Tr S.Column.Launch}"'),
    @('Header="Launcher"', 'Header="{l:Tr S.Column.Launcher}"'),
    @('Header="ABI"', 'Header="{l:Tr S.Column.Abi}"'),
    @('Header="Libraries"', 'Header="{l:Tr S.Column.Libraries}"'),
    @('Header="Size"', 'Header="{l:Tr S.Column.Size}"'),
    @('Header="Feature"', 'Header="{l:Tr S.Column.Feature}"'),
    @('Header="OpenGL ES"', 'Header="{l:Tr S.Column.OpenGl}"'),
    @('Header="Version"', 'Header="{l:Tr S.Column.Version}"'),
    @('Header="Library"', 'Header="{l:Tr S.Column.Library}"'),
    @('Header="Type"', 'Header="{l:Tr S.Column.Type}"'),
    @('Header="Required"', 'Header="{l:Tr S.Column.Required}"'),
    @('Header="Category"', 'Header="{l:Tr S.Column.Category}"'),
    @('Header="Files"', 'Header="{l:Tr S.Column.Files}"'),
    @('Header="Uncompressed"', 'Header="{l:Tr S.Column.Uncompressed}"'),
    @('Header="Compressed"', 'Header="{l:Tr S.Column.Compressed}"'),
    @('Header="Share"', 'Header="{l:Tr S.Column.Share}"'),
    @('Header="File"', 'Header="{l:Tr S.Column.File}"'),
    @('Header="Classes"', 'Header="{l:Tr S.Column.Classes}"'),
    @('Header="Methods"', 'Header="{l:Tr S.Column.Methods}"'),
    @('Header="Fields"', 'Header="{l:Tr S.Column.Fields}"'),
    @('Header="Strings"', 'Header="{l:Tr S.Column.Strings}"'),
    @('Header="Path"', 'Header="{l:Tr S.Column.Path}"'),
    @('Header="Ratio"', 'Header="{l:Tr S.Column.Ratio}"'),
    @('Header="Method"', 'Header="{l:Tr S.Column.Method}"'),
    @('Header="Modified"', 'Header="{l:Tr S.Column.Modified}"'),
    @('Header="Scheme"', 'Header="{l:Tr S.Column.Scheme}"'),
    @('Header="Present"', 'Header="{l:Tr S.Column.Present}"'),
    @('Header="Verified"', 'Header="{l:Tr S.Column.Verified}"'),
    @('Header="Digest"', 'Header="{l:Tr S.Column.Digest}"'),
    @('Header="SDK range"', 'Header="{l:Tr S.Column.SdkRange}"'),
    @('Header="Detail"', 'Header="{l:Tr S.Column.Detail}"'),
    @('Text="APK information viewer"', 'Text="{l:Tr S.App.Tagline}"')
)

$applied = 0
foreach ($pair in $pairs) {
    if ($text.Contains($pair[0])) {
        $text = $text.Replace($pair[0], $pair[1])
        $applied++
    }
}

# Palette references must be dynamic so the theme can be swapped at runtime.
$text = [regex]::Replace($text, '\{StaticResource (WindowBackgroundBrush|SurfaceBrush|SurfaceAltBrush|LineBrush|LineStrongBrush|TextPrimaryBrush|TextSecondaryBrush|TextTertiaryBrush|AccentBrush|AccentDarkBrush|AccentLightBrush|SelectionBrush|HoverBrush|RowHoverBrush|SuccessBrush|SuccessLightBrush|WarningBrush|WarningLightBrush|CriticalBrush|CriticalLightBrush|InfoLightBrush|ChipBrush|IconTileBrush|IconGlyphBrush|ScrollThumbBrush|ScrollThumbHoverBrush|ScrollThumbActiveBrush|ButtonHoverBrush|ButtonPressedBrush|ButtonDisabledBrush|ButtonDisabledBorderBrush|ButtonDisabledTextBrush|ProgressTrackBrush|HeaderForegroundBrush|GridLineBrush|SortArrowBrush|EmptyBorderBrush|DropOverlayBrush|TextOnAccentBrush)\}', '{DynamicResource $1}')

# Remaining hard coded colors become palette keys.
$colorMap = @{
    '"#F6F6F6"' = '"{DynamicResource IconTileBrush}"'
    '"#B4B4B4"' = '"{DynamicResource IconGlyphBrush}"'
    '"#F0F0F0"' = '"{DynamicResource ChipBrush}"'
    '"#180078D4"' = '"{DynamicResource DropOverlayBrush}"'
    '"#C9C9C9"' = '"{DynamicResource EmptyBorderBrush}"'
    '"White"'  = '"{DynamicResource TextOnAccentBrush}"'
}
foreach ($key in $colorMap.Keys) { $text = $text.Replace('Value=' + $key, 'Value=' + $colorMap[$key]); $text = $text.Replace($key, $colorMap[$key]) }

# Namespace for the localization extension.
if (-not $text.Contains('xmlns:l=')) {
    $text = $text.Replace('xmlns:x="http://schemas.microsoft.com/winfx/2006/xaml"', 'xmlns:x="http://schemas.microsoft.com/winfx/2006/xaml"' + "`r`n" + '        xmlns:l="clr-namespace:XApkViewer.Localization"')
}

Set-Content $path -Value $text -NoNewline -Encoding utf8
Write-Output "applied $applied replacements"

# Report leftovers that still hold literal UI text.
$left = [regex]::Matches($text, '(?:Text|Content|Header|ToolTip)="([^"{}]+)"') | ForEach-Object { $_.Groups[1].Value } | Sort-Object -Unique
Write-Output '--- remaining literals ---'
$left | ForEach-Object { Write-Output $_ }
