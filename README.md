# x-apk-viewer

Lightweight APK information viewer for Windows 10 and later. A single `xapk.exe`
opens from Explorer, accepts drag and drop, and produces full reports from the
command line. Analysis is read only: the APK is never modified and no file is
extracted to disk.

## Builds

| Folder | Executable | Size | Requirement |
| --- | --- | --- | --- |
| `dist/framework-dependent` | `xapk.exe` | about 0.55 MB | .NET 8 Desktop Runtime (8.0.28 or later patch) |
| `dist/standalone` | `xapk.exe` | about 63 MB | none, the runtime is embedded |

Both executables are single files. The standalone build is compressed and
extracts its native libraries to a temporary folder on first start.

## Version scheme

The version follows `S:/agent/prompt_when-dev.md`: `versionCode` is the positive
integer magicnum, `versionName` is `dev<magicnum>`. A temporary test build uses
magicnum 0, which yields versionCode 0 and versionName `dev`.

The magicnum is a single project property, so a new build needs one value:

```
dotnet publish ... -p:MagicNum=2
```

Current build: versionCode 2, versionName `dev2`. The value is surfaced in four
places: the window title, the status bar, `--version` and the report header, and
the file properties (`File version 2.0.0.0`, `Product version dev2`).

## Appearance and language

The interface follows the Windows application theme. Light and dark palettes are
swapped at runtime, including the window title bar, and the two second poll keeps
the viewer in step when the system theme changes while it is open. The `More`
menu pins the theme to Follow system, Light or Dark.

Language follows the Windows display language: Chinese systems start in Simplified
Chinese, all others in English. Switching through the `More` menu takes effect
immediately by reloading the window with the current file. Interface chrome,
overview labels, permission and component tables, signature details and the issue
list are translated; command line output is always English so scripts stay stable.

Both preferences are stored in `%LOCALAPPDATA%\x-apk-viewer\settings.json`:

```json
{ "Language": "auto", "Theme": "auto" }
```

`Language` accepts `auto`, `en` and `zh`; `Theme` accepts `auto`, `light` and
`dark`. Deleting the file restores the defaults.

## Usage

```
xapk.exe                                 Open the graphical viewer
xapk.exe <apk-file>                      Open the viewer with that package loaded
xapk.exe <apk-file> --text               Print the full report to standard output
xapk.exe <apk-file> --json [--files]     Print a JSON report; --files includes the ZIP entry list
xapk.exe <apk-file> --output <path>      Write the report to a .json or .txt file
xapk.exe --register [--silent]           Add the viewer to Explorer's Open with menu for .apk files
xapk.exe --unregister                    Remove that registration
xapk.exe --help | --version
```

Exit codes: `0` success, `1` the file could not be analyzed, `2` invalid command
line.

The registration is written under `HKEY_CURRENT_USER`, needs no administrator
rights, and never changes the machine wide association of `.apk` files.

Command line output works through pipes and redirection, including `cmd.exe`.
Because the executable uses the console subsystem, a graphical launch hides the
console immediately; a launch from an existing console (for example PowerShell)
starts a detached instance so the shell prompt returns at once.

## What is reported

File

- Size in bytes and in human units, modification time, MD5, SHA-1, SHA-256

Application

- Label, package name, version name, version code and version code major
- Install location, shared user ID, split name and feature split flags

SDK and platform

- Minimum, target and maximum SDK with Android release names
- Compile SDK, platform build version, codenames for preview releases
- Declared ABIs with native library counts and sizes

Application flags

- Debuggable, allow backup, test only, extract native libraries, RTL support
- Cleartext traffic, legacy external storage, hardware acceleration, large heap
- Theme, process, backup agent, network security config, component factory

Manifest structure

- All permissions with known protection level, group and notes
- Permission definitions declared by the application
- Activities, activity aliases, services, receivers and providers with exported
  state, permission, launch mode and intent filters
- Launcher entries, features, shared libraries, meta-data, screen declarations
- The complete decoded manifest as formatted XML

Signature

- JAR signing (v1): manifest entry digests, signature file digest, PKCS#7
  signature verification, and entries that the manifest does not protect
- APK Signature Scheme v2, v3 and v3.1: chunked content digest verification,
  signature verification against the signing certificate, SDK ranges
- v4 sidecar detection, signing block layout and entry sizes
- Every certificate with subject, issuer, serial, validity, key algorithm and
  size, signature algorithm, SHA-1 and SHA-256 fingerprints

Contents

- Size by category (DEX, resources, native libraries, assets, resource table,
  manifest, META-INF, other) with file counts and shares
- DEX files with version, class, method, field and string counts
- Largest files and the complete ZIP entry list with size, compressed size,
  ratio, compression method and DOS timestamp
- ZIP structure: central directory offset and size, ZIP64 flag, archive comment

Issues

- Debuggable builds, test only builds, missing or low target SDK
- Exported components without a permission, missing explicit `android:exported`
- Cleartext traffic, native library extraction, backup on debuggable builds
- Signature status, expired certificates, DEX method limit, unsafe ZIP paths

## Implementation notes

The analysis is implemented without external dependencies. `AndroidManifest.xml`
is decoded by a native binary XML (AXML) reader, resource references are resolved
through the compiled resource table (`resources.arsc`), permissions are annotated
from a curated table, and signature verification follows the APK Signature Scheme
v2/v3 specification including the per section chunked digest. The JAR signature is
verified as PKCS#7 SignedData with the message digest attribute. Results agree with
`apksigner verify --print-certs` on the sample set used during development.

## Project layout

```
src/XApk.Viewer
  Apk/            binary XML, resource table, ZIP, DEX and signature readers
  Cli/            command line parsing and text/JSON report writers
  Models/         report model
  Registration/   per user Open with registration
  Theme/          Windows 10 style resources
  ViewModels/     presentation model
  MainWindow.xaml viewer window
  Program.cs      entry point: console mode or graphical mode
tools/IconGen     icon generator (development only)
scripts/          helper scripts for capture and manual verification
```

## Build from source

```
dotnet build src/XApk.Viewer/xapk.csproj -c Release -p:MagicNum=<n>
dotnet restore src/XApk.Viewer/xapk.csproj -r win-x64 -p:RuntimeFrameworkVersion=8.0.28
dotnet publish src/XApk.Viewer/xapk.csproj -c Release -r win-x64 --self-contained false \
  -p:PublishSingleFile=true -p:RuntimeFrameworkVersion=8.0.28 -p:MagicNum=<n> \
  -o dist/framework-dependent --no-restore
dotnet restore src/XApk.Viewer/xapk.csproj -r win-x64 -p:RuntimeFrameworkVersion=8.0.28 -p:SelfContained=true
dotnet publish src/XApk.Viewer/xapk.csproj -c Release -r win-x64 --self-contained true \
  -p:PublishSingleFile=true -p:EnableCompressionInSingleFile=true \
  -p:IncludeNativeLibrariesForSelfExtract=true -p:RuntimeFrameworkVersion=8.0.28 -p:MagicNum=<n> \
  -o dist/standalone --no-restore
```

The runtime packs are not part of the SDK, so the first publish needs NuGet access.
