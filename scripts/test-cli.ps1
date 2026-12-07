$ErrorActionPreference = 'Continue'
$exe = 'Q:\Dev\Projects\x-apk-viewer\src\XApk.Viewer\bin\Debug\net8.0-windows\xapk.exe'
$samples = @(
    'Q:\Dev\Projects\lienzo-color-app\Lienzo-build9-debug.apk',
    'Y:\Work\Jwulong\xnotif\dist\xnotif-dev2-debug.apk',
    'S:\UNISOFT\UotanToolBox-3.3.0\APK\Magisk-v27.0.apk',
    'S:\UNISOFT\AirDroid Cast\IncludeAdb\android_server.apk',
    'S:\UNISOFT\KXTVhelper\Debug\APPS\dangbeimarket_4.2.262_znds.apk',
    'Q:\Dev\Projects\RE_EdifierConnect\apk\EC_v8.5.6_303-jiagu_1796215155.apk'
)

foreach ($file in $samples) {
    Write-Output "=== $file"
    $sw = [Diagnostics.Stopwatch]::StartNew()
    $json = & $exe $file --json 2>&1 | Out-String
    $sw.Stop()
    try {
        $o = $json | ConvertFrom-Json
        Write-Output ("  {0} ms | pkg={1} | label={2} | status={3} | schemes={4} | min={5} target={6} | abis={7}" -f `
            [int]$sw.Elapsed.TotalMilliseconds, $o.manifest.package, $o.manifest.label, $o.signature.status, `
            $o.signature.summary, $o.manifest.minSdk, $o.manifest.targetSdk, ($o.contents.abis.name -join ','))
        if ($o.signature.error) { Write-Output ("  signature error: " + $o.signature.error) }
        foreach ($cert in $o.signature.certificates) {
            Write-Output ("  cert: {0} | {1} | {2}" -f $cert.subject, $cert.sha256, $cert.schemes)
        }
    }
    catch {
        Write-Output "  JSON FAIL: $($json.Substring(0, [Math]::Min(400, $json.Length)))"
    }
}
