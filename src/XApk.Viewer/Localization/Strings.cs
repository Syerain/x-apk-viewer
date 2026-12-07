using System.Globalization;

namespace XApkViewer.Localization;

/// <summary>
/// Central translation table. Keys are stable identifiers; every key carries an
/// English and a Simplified Chinese text. The active language is chosen from the
/// user setting or, when set to automatic, from the Windows UI language.
/// </summary>
internal static class S
{
    public enum Language
    {
        English,
        Chinese,
    }

    private static readonly Dictionary<string, (string En, string Zh)> Table = new(StringComparer.Ordinal)
    {
        // Window chrome
        ["S.App.Tagline"] = ("APK information viewer", "APK 信息查看器"),
        ["S.Btn.Open"] = ("Open...", "打开..."),
        ["S.Btn.OpenApk"] = ("Open APK...", "打开 APK..."),
        ["S.Btn.OpenAnother"] = ("Open another APK...", "打开其他 APK..."),
        ["S.Btn.Export"] = ("Export report...", "导出报告..."),
        ["S.Btn.CopySummary"] = ("Copy summary", "复制摘要"),
        ["S.Btn.CopySha256"] = ("Copy SHA-256", "复制 SHA-256"),
        ["S.Btn.CopyManifest"] = ("Copy manifest", "复制清单"),
        ["S.Btn.Register"] = ("Add to Open with menu", "加入“打开方式”菜单"),
        ["S.Btn.Dismiss"] = ("Dismiss", "关闭"),
        ["S.Tip.Open"] = ("Open an APK file (Ctrl+O)", "打开 APK 文件 (Ctrl+O)"),
        ["S.Tip.Export"] = ("Save a text or JSON report (Ctrl+E)", "保存文本或 JSON 报告 (Ctrl+E)"),
        ["S.Tip.CopySummary"] = ("Copy the key metadata to the clipboard", "将关键元信息复制到剪贴板"),
        ["S.Menu.Language"] = ("Language", "语言"),
        ["S.Menu.Theme"] = ("Theme", "主题"),
        ["S.Menu.Theme.Auto"] = ("Follow system", "跟随系统"),
        ["S.Menu.Theme.Light"] = ("Light", "浅色"),
        ["S.Menu.Theme.Dark"] = ("Dark", "深色"),
        ["S.Menu.Language.Auto"] = ("Follow system", "跟随系统"),
        ["S.Menu.IfNeeded"] = ("More", "更多"),

        // Tabs
        ["S.Tab.Overview"] = ("Overview", "概览"),
        ["S.Tab.Permissions"] = ("Permissions", "权限"),
        ["S.Tab.Components"] = ("Components", "组件"),
        ["S.Tab.Compatibility"] = ("Compatibility", "兼容性"),
        ["S.Tab.Signature"] = ("Signature", "签名"),
        ["S.Tab.Contents"] = ("Contents", "内容"),
        ["S.Tab.Files"] = ("Files", "文件"),
        ["S.Tab.Manifest"] = ("Manifest", "清单"),
        ["S.Tab.Issues"] = ("Issues", "问题"),

        // Sidebar and common
        ["S.Common.Filter"] = ("Filter", "筛选"),
        ["S.Common.None"] = ("none", "无"),
        ["S.Sidebar.SignatureVerification"] = ("Signature verification", "签名校验"),
        ["S.Sidebar.NoFile"] = ("Drop an APK to inspect it", "拖入 APK 以查看信息"),
        ["S.Sidebar.PackageUnreadable"] = ("package name not readable", "包名不可读"),
        ["S.Sidebar.Version"] = ("Version", "版本"),
        ["S.Sidebar.NoFileLoaded"] = ("No file loaded", "未载入文件"),

        // Empty state
        ["S.Empty.Title"] = ("Drop an APK here", "将 APK 拖到此处"),
        ["S.Empty.Hint"] = (
            "Open a package with the button below, drag one onto this window, pass a path on the command line, or use Explorer's Open with menu.",
            "可用下方按钮选择文件、把 APK 拖入本窗口、在命令行传入路径，或通过资源管理器的“打开方式”打开。"),
        ["S.Empty.ReadOnly"] = (
            "Read only: the APK is never modified, and no files are extracted to disk.",
            "只读：不会修改 APK，也不会向磁盘解压任何文件。"),

        // Busy and error
        ["S.Busy.Title"] = ("Reading package", "正在读取安装包"),
        ["S.Error.Title"] = ("The file could not be opened", "无法打开该文件"),
        ["S.Error.FileMissing"] = ("The selected file does not exist.", "所选文件不存在。"),
        ["S.Busy.Opening"] = ("Reading the package...", "正在读取安装包..."),
        ["S.Error.Unexpected"] = ("The analysis failed unexpectedly: {0}", "分析过程发生意外错误：{0}"),

        // Overview cards
        ["S.Card.Application"] = ("Application", "应用信息"),
        ["S.Card.Sdk"] = ("SDK and compatibility", "SDK 与兼容性"),
        ["S.Card.Flags"] = ("Application flags", "应用标志"),
        ["S.Card.Signature"] = ("Signature", "签名"),
        ["S.Card.Contents"] = ("Contents", "内容构成"),
        ["S.Card.DexResources"] = ("DEX and resources", "DEX 与资源"),
        ["S.Card.Components"] = ("Declared components", "已声明组件"),

        ["S.Field.Label"] = ("Label", "应用名称"),
        ["S.Field.Package"] = ("Package", "包名"),
        ["S.Field.VersionName"] = ("Version name", "版本名"),
        ["S.Field.VersionCode"] = ("Version code", "版本号"),
        ["S.Field.InstallLocation"] = ("Install location", "安装位置"),
        ["S.Field.SharedUserId"] = ("Shared user ID", "共享用户 ID"),
        ["S.Field.Split"] = ("Split", "拆分名"),
        ["S.Field.FeatureSplit"] = ("Feature split", "功能拆分"),
        ["S.Field.Process"] = ("Process", "进程名"),
        ["S.Field.MinSdk"] = ("Minimum SDK", "最低 SDK"),
        ["S.Field.TargetSdk"] = ("Target SDK", "目标 SDK"),
        ["S.Field.MaxSdk"] = ("Maximum SDK", "最高 SDK"),
        ["S.Field.CompileSdk"] = ("Compile SDK", "编译 SDK"),
        ["S.Field.PlatformBuild"] = ("Platform build", "平台构建版本"),
        ["S.Field.NativeAbis"] = ("Native ABIs", "原生 ABI"),
        ["S.Field.ScreenDeclarations"] = ("Screen declarations", "屏幕声明"),
        ["S.Field.Features"] = ("Features", "特性要求"),
        ["S.Field.Libraries"] = ("Libraries", "库依赖"),
        ["S.Field.Debuggable"] = ("Debuggable", "可调试"),
        ["S.Field.AllowBackup"] = ("Allow backup", "允许备份"),
        ["S.Field.TestOnly"] = ("Test only", "仅测试"),
        ["S.Field.ExtractNativeLibs"] = ("Extract native libs", "安装时解压原生库"),
        ["S.Field.SupportsRtl"] = ("Supports RTL", "支持从右到左布局"),
        ["S.Field.CleartextTraffic"] = ("Cleartext traffic", "允许明文流量"),
        ["S.Field.LegacyStorage"] = ("Legacy external storage", "旧版外部存储"),
        ["S.Field.HardwareAccelerated"] = ("Hardware accelerated", "硬件加速"),
        ["S.Field.LargeHeap"] = ("Large heap", "大堆内存"),
        ["S.Field.Theme"] = ("Theme", "主题资源"),
        ["S.Field.NetworkSecurityConfig"] = ("Network security config", "网络安全配置"),
        ["S.Field.BackupAgent"] = ("Backup agent", "备份代理"),
        ["S.Field.ComponentFactory"] = ("Component factory", "组件工厂"),
        ["S.Field.Status"] = ("Status", "状态"),
        ["S.Field.Verified"] = ("Verified", "校验结果"),
        ["S.Field.Schemes"] = ("Schemes", "签名方案"),
        ["S.Field.SigningBlock"] = ("Signing block", "签名块"),
        ["S.Field.Certificates"] = ("Certificates", "证书数量"),
        ["S.Field.Signer"] = ("Signer", "签名者"),
        ["S.Field.CertificateSha256"] = ("Certificate SHA-256", "证书 SHA-256"),
        ["S.Field.Validity"] = ("Validity", "有效期"),
        ["S.Field.V1Signature"] = ("v1 signature", "v1 签名"),
        ["S.Field.ZipEntries"] = ("ZIP entries", "ZIP 条目"),
        ["S.Field.Uncompressed"] = ("Uncompressed", "解压后大小"),
        ["S.Field.Compressed"] = ("Compressed", "压缩后大小"),
        ["S.Field.CompressionRatio"] = ("Compression ratio", "压缩率"),
        ["S.Field.CentralDirectory"] = ("Central directory", "中央目录"),
        ["S.Field.NativeLibraries"] = ("Native libraries", "原生库"),
        ["S.Field.ResourceFiles"] = ("Resource files", "资源文件"),
        ["S.Field.AssetFiles"] = ("Asset files", "Assets 文件"),
        ["S.Field.ZipComment"] = ("ZIP comment", "ZIP 注释"),
        ["S.Field.DexFiles"] = ("DEX files", "DEX 文件数"),
        ["S.Field.DexClasses"] = ("DEX classes", "DEX 类数"),
        ["S.Field.DexMethods"] = ("DEX methods", "DEX 方法数"),
        ["S.Field.DexFields"] = ("DEX fields", "DEX 字段数"),
        ["S.Field.DexStrings"] = ("DEX strings", "DEX 字符串数"),
        ["S.Field.ResourcePackages"] = ("Resource packages", "资源包"),
        ["S.Field.ResourceTypes"] = ("Resource types", "资源类型数"),
        ["S.Field.ResourceEntries"] = ("Resource entries", "资源条目数"),
        ["S.Field.ResourceConfigs"] = ("Resource configs", "资源配置数"),
        ["S.Field.ResourcesArsc"] = ("resources.arsc", "resources.arsc"),
        ["S.Field.Activities"] = ("Activities", "Activity 数"),
        ["S.Field.ActivityAliases"] = ("Activity aliases", "Activity 别名数"),
        ["S.Field.Services"] = ("Services", "Service 数"),
        ["S.Field.Receivers"] = ("Receivers", "Receiver 数"),
        ["S.Field.Providers"] = ("Providers", "Provider 数"),
        ["S.Field.Launchers"] = ("Launcher entries", "启动入口数"),
        ["S.Field.PermissionCount"] = ("Permissions", "权限数"),
        ["S.Field.DangerousPermissions"] = ("Dangerous permissions", "危险权限数"),
        ["S.Field.PermissionDefinitions"] = ("Permission definitions", "自定义权限数"),
        ["S.Field.MetaDataEntries"] = ("Meta-data entries", "meta-data 条目数"),

        // Sidebar quick facts
        ["S.Quick.File"] = ("File", "文件"),
        ["S.Quick.Size"] = ("Size", "大小"),
        ["S.Quick.Modified"] = ("Modified", "修改时间"),
        ["S.Quick.Signature"] = ("Signature", "签名"),
        ["S.Quick.Signer"] = ("Signer", "签名者"),
        ["S.Quick.Package"] = ("Package", "包名"),
        ["S.Quick.Sdk"] = ("Min / target SDK", "最低 / 目标 SDK"),
        ["S.Quick.Abis"] = ("ABIs", "ABI"),
        ["S.Quick.Sha256"] = ("SHA-256", "SHA-256"),

        // Values
        ["S.Value.NotSet"] = ("not set", "未设置"),
        ["S.Value.True"] = ("True", "是"),
        ["S.Value.False"] = ("False", "否"),
        ["S.Value.Yes"] = ("yes", "是"),
        ["S.Value.No"] = ("no", "否"),
        ["S.Value.None"] = ("none", "无"),
        ["S.Value.Unknown"] = ("unknown", "未知"),
        ["S.Value.NotPresent"] = ("not present", "不存在"),
        ["S.Value.Present"] = ("present", "存在"),
        ["S.Value.Absent"] = ("absent", "不存在"),
        ["S.Value.Verified"] = ("verified", "已校验"),
        ["S.Status.Verified"] = ("Verified", "已校验"),
        ["S.Status.V1Only"] = ("Verified (v1 only)", "已校验（仅 v1）"),
        ["S.Status.Invalid"] = ("Signature invalid", "签名无效"),
        ["S.Status.NotSigned"] = ("Not signed", "未签名"),
        ["S.Status.Failed"] = ("Verification failed", "校验失败"),
        ["S.Status.Unverified"] = ("Unverified", "未校验"),
        ["S.Value.Failed"] = ("failed", "失败"),
        ["S.Value.NotChecked"] = ("not checked", "未检查"),
        ["S.Value.NotAvailable"] = ("not available", "不可用"),
        ["S.Value.Stored"] = ("Stored", "存储"),
        ["S.Value.Deflated"] = ("Deflated", "Deflate 压缩"),
        ["S.Value.Standard"] = ("standard", "standard"),
        ["S.Value.SingleTop"] = ("singleTop", "singleTop"),
        ["S.Value.SingleTask"] = ("singleTask", "singleTask"),
        ["S.Value.SingleInstance"] = ("singleInstance", "singleInstance"),
        ["S.Value.SingleInstancePerTask"] = ("singleInstancePerTask", "singleInstancePerTask"),
        ["S.SigSummaryBadge"] = ("Signature verification", "签名校验"),
        ["S.Value.SelfSigned"] = ("self signed", "自签名"),
        ["S.Scheme.V1"] = ("JAR signing (v1)", "JAR 签名 (v1)"),
        ["S.Scheme.V2"] = ("APK Signature Scheme v2", "APK 签名方案 v2"),
        ["S.Scheme.V3"] = ("APK Signature Scheme v3", "APK 签名方案 v3"),
        ["S.Scheme.V31"] = ("APK Signature Scheme v3.1", "APK 签名方案 v3.1"),
        ["S.Scheme.SourceStamp"] = ("Source stamp", "源戳"),
        ["S.Value.IssuedBy"] = ("issued by {0}", "签发者 {0}"),

        // Protection levels and assessment values produced by the analyzer
        ["S.Value.ProtectionNormal"] = ("normal", "普通"),
        ["S.Value.ProtectionDangerous"] = ("dangerous", "危险"),
        ["S.Value.ProtectionSignature"] = ("signature", "签名级"),
        ["S.Value.ProtectionSpecial"] = ("special", "特殊访问"),
        ["S.Value.ProtectionSystem"] = ("system", "系统"),
        ["S.Value.ProtectionCustom"] = ("custom", "自定义"),
        ["S.Value.ProtectionUnknown"] = ("unknown", "未知"),

        // Content categories produced by the analyzer
        ["S.Category.Dex"] = ("DEX bytecode", "DEX 字节码"),
        ["S.Category.Resources"] = ("Resources", "资源"),
        ["S.Category.Native"] = ("Native libraries", "原生库"),
        ["S.Category.Assets"] = ("Assets", "Assets"),
        ["S.Category.Arsc"] = ("Resource table", "资源表"),
        ["S.Category.Manifest"] = ("Manifest", "清单"),
        ["S.Category.MetaInf"] = ("META-INF metadata", "META-INF 元数据"),
        ["S.Category.Other"] = ("Other", "其他"),
        ["S.Value.SizeAndBytes"] = ("{0}   ({1:N0} bytes)", "{0}   ({1:N0} 字节)"),
        ["S.Value.SizeAndBytesShort"] = ("{0}  ({1:N0} bytes)", "{0}  ({1:N0} 字节)"),
        ["S.Value.LibrariesAndSize"] = ("{0} libraries, {1}", "{0} 个库，{1}"),
        ["S.Value.FilesAndSize"] = ("{0:N0} files  ·  {1}", "{0:N0} 个文件  ·  {1}"),
        ["S.Value.Plain"] = ("{0}", "{0}"),

        // Signature summary banner
        ["S.Sig.SummaryVerified"] = (
            "The APK Signature Scheme content digests and signatures match the bytes of this file.",
            "APK 签名方案的内容摘要与签名均与本文件字节一致。"),
        ["S.Sig.SummaryV1Only"] = (
            "Only the legacy JAR signature verifies. Android 11 and later require APK Signature Scheme v2 or newer.",
            "仅旧版 JAR 签名校验通过。Android 11 及更高版本要求 APK 签名方案 v2 或更新方案。"),
        ["S.Sig.SummaryNotSigned"] = (
            "No JAR, v2 or v3 signing data was found. Android will refuse to install this package.",
            "未发现 JAR、v2 或 v3 签名数据，Android 将拒绝安装该安装包。"),
        ["S.Sig.SummaryInvalid"] = (
            "Signature verification failed. The file may have been modified after signing, or the signing data is malformed.",
            "签名校验失败。文件可能在签名后被修改，或签名数据格式损坏。"),
        ["S.Sig.SummaryUnknown"] = (
            "Signature analysis did not complete. See the details below.",
            "签名分析未完成，请查看下方详细信息。"),
        ["S.Sig.SummaryEmpty"] = (
            "Open an APK file to inspect its signing data.",
            "打开 APK 文件以查看其签名数据。"),
        ["S.Sig.Schemes"] = ("Signature schemes", "签名方案"),
        ["S.Sig.Certificates"] = ("Certificates", "证书"),
        ["S.Sig.Details"] = ("Verification details", "校验详情"),
        ["S.Sig.NoCertificate"] = (
            "No signing certificate could be extracted from this file.",
            "无法从该文件中提取签名证书。"),

        // Permissions tab
        ["S.Perm.Title"] = ("Permissions", "权限"),
        ["S.Perm.Empty"] = ("No permissions are declared in the manifest.", "清单未声明任何权限。"),
        ["S.Column.Permission"] = ("Permission", "权限"),
        ["S.Column.Protection"] = ("Protection", "保护级别"),
        ["S.Column.Group"] = ("Group", "分组"),
        ["S.Column.Dangerous"] = ("Dangerous", "危险"),
        ["S.Column.MaxSdk"] = ("Max SDK", "最高 SDK"),
        ["S.Column.Note"] = ("Note", "说明"),

        // Components tab
        ["S.Comp.Title"] = ("Components", "组件"),
        ["S.Comp.Empty"] = ("No components are declared in the manifest.", "清单未声明任何组件。"),
        ["S.Comp.All"] = ("All components", "全部组件"),
        ["S.Kind.Activity"] = ("Activity", "活动"),
        ["S.Kind.ActivityAlias"] = ("Activity alias", "活动别名"),
        ["S.Kind.Service"] = ("Service", "服务"),
        ["S.Kind.Receiver"] = ("Receiver", "广播接收器"),
        ["S.Kind.Provider"] = ("Provider", "提供者"),
        ["S.Busy.Dropping"] = ("Drop to inspect", "松开以查看"),
        ["S.Column.Kind"] = ("Kind", "类型"),
        ["S.Column.Component"] = ("Component", "组件"),
        ["S.Column.Exported"] = ("Exported", "导出"),
        ["S.Column.Launch"] = ("Launch", "启动模式"),
        ["S.Column.Launcher"] = ("Launcher", "启动入口"),
        ["S.Column.IntentFilters"] = ("Intent filters", "Intent 过滤器"),

        // Compatibility tab
        ["S.Compat.NativeAbis"] = ("Native ABIs", "原生 ABI"),
        ["S.Compat.Screens"] = ("Screen and configuration declarations", "屏幕与配置声明"),
        ["S.Compat.Features"] = ("Declared features", "声明的特性"),
        ["S.Compat.Libraries"] = ("Libraries", "库"),
        ["S.Column.Abi"] = ("ABI", "ABI"),
        ["S.Column.Libraries"] = ("Libraries", "库数量"),
        ["S.Column.Size"] = ("Size", "大小"),
        ["S.Column.Feature"] = ("Feature", "特性"),
        ["S.Column.OpenGl"] = ("OpenGL ES", "OpenGL ES"),
        ["S.Column.Version"] = ("Version", "版本"),
        ["S.Column.Library"] = ("Library", "库"),
        ["S.Column.Type"] = ("Type", "类型"),
        ["S.Column.Required"] = ("Required", "必需"),

        // Contents tab
        ["S.Contents.Categories"] = ("Size by category", "按类别统计"),
        ["S.Contents.DexFiles"] = ("DEX files", "DEX 文件"),
        ["S.Contents.Largest"] = ("Largest files", "最大文件"),
        ["S.Column.Category"] = ("Category", "类别"),
        ["S.Column.Files"] = ("Files", "文件数"),
        ["S.Column.Uncompressed"] = ("Uncompressed", "解压后"),
        ["S.Column.Compressed"] = ("Compressed", "压缩后"),
        ["S.Column.Share"] = ("Share", "占比"),
        ["S.Column.File"] = ("File", "文件"),
        ["S.Column.Classes"] = ("Classes", "类数"),
        ["S.Column.Methods"] = ("Methods", "方法数"),
        ["S.Column.Fields"] = ("Fields", "字段数"),
        ["S.Column.Strings"] = ("Strings", "字符串数"),
        ["S.Column.Path"] = ("Path", "路径"),

        // Files tab
        ["S.Files.Title"] = ("ZIP entries", "ZIP 条目"),
        ["S.Column.Ratio"] = ("Ratio", "压缩率"),
        ["S.Column.Method"] = ("Method", "压缩方式"),
        ["S.Column.Modified"] = ("Modified", "修改时间"),

        // Manifest tab
        ["S.Manifest.Title"] = ("AndroidManifest.xml", "AndroidManifest.xml"),
        ["S.Manifest.Hint"] = (
            "Decoded from the binary XML format. Resource references appear as 0x identifiers.",
            "由二进制 XML 格式解码得到。资源引用以 0x 标识符形式出现。"),

        // Issues tab
        ["S.Issues.Title"] = ("Warnings and observations", "警告与观察"),
        ["S.Issues.Hint"] = (
            "Derived from the manifest, the contents and the signature results. These are informational and do not modify the file.",
            "根据清单、内容构成与签名结果推导。此类信息仅供参考，不会修改文件。"),
        ["S.Issues.Empty"] = (
            "No warnings or observations were generated for this file.",
            "该文件未产生任何警告或观察项。"),
        ["S.Issues.Critical"] = ("Critical", "严重"),
        ["S.Issues.Warning"] = ("Warning", "警告"),
        ["S.Issues.Info"] = ("Info", "提示"),

        // Issues produced by the analyzer
        ["S.Issue.Empty.Title"] = ("Empty file", "文件为空"),
        ["S.Issue.Empty.Detail"] = ("The APK has no content.", "该 APK 不含任何内容。"),
        ["S.Issue.Debuggable.Title"] = ("Application is debuggable", "应用可调试"),
        ["S.Issue.Debuggable.Detail"] = (
            "android:debuggable is true. A debuggable build allows attaching a debugger and exposing internal data; it is not suitable for distribution.",
            "android:debuggable 为 true。可调试构建允许附加调试器并暴露内部数据，不适合对外分发。"),
        ["S.Issue.TestOnly.Title"] = ("Test only build", "仅测试构建"),
        ["S.Issue.TestOnly.Detail"] = (
            "android:testOnly is true, so the package cannot be installed through normal channels.",
            "android:testOnly 为 true，该安装包无法通过常规渠道安装。"),
        ["S.Issue.NotSigned.Title"] = ("APK is not signed", "APK 未签名"),
        ["S.Issue.NotSigned.Detail"] = (
            "No JAR signature, APK Signature Scheme v2 or v3 block was found. Android will refuse to install this package.",
            "未找到 JAR 签名或 APK 签名方案 v2、v3 数据块。Android 将拒绝安装该安装包。"),
        ["S.Issue.BadSignature.Title"] = ("Signature verification failed", "签名校验失败"),
        ["S.Issue.BadSignature.Detail"] = (
            "The signing data does not match the contents of the file: {0}",
            "签名数据与文件内容不一致：{0}"),
        ["S.Issue.V1Only.Title"] = ("Legacy v1 signature only", "仅存在旧版 v1 签名"),
        ["S.Issue.V1Only.Detail"] = (
            "Only JAR signing (v1) is present. Android 11 and later require at least APK Signature Scheme v2, and v1 does not protect the ZIP structure.",
            "仅存在 JAR 签名 (v1)。Android 11 及更高版本至少要求 APK 签名方案 v2，且 v1 不能保护 ZIP 结构。"),
        ["S.Issue.NoMinSdk.Title"] = ("No minimum SDK declared", "未声明最低 SDK"),
        ["S.Issue.NoMinSdk.Detail"] = (
            "The manifest does not declare uses-sdk minSdkVersion.",
            "清单未声明 uses-sdk 的 minSdkVersion。"),
        ["S.Issue.NoTargetSdk.Title"] = ("No target SDK declared", "未声明目标 SDK"),
        ["S.Issue.NoTargetSdk.Detail"] = (
            "Applications without targetSdkVersion run in a compatibility mode on current Android versions.",
            "未声明 targetSdkVersion 的应用会在当前 Android 版本上以兼容模式运行。"),
        ["S.Issue.LowTargetSdk.Title"] = ("Low target SDK", "目标 SDK 偏低"),
        ["S.Issue.LowTargetSdk.Detail"] = (
            "targetSdkVersion is {0}. Google Play requires a recent target API level, and current Android releases apply compatibility behavior below API 33.",
            "targetSdkVersion 为 {0}。Google Play 要求较新的目标 API 级别，且当前 Android 版本对低于 API 33 的应用启用兼容行为。"),
        ["S.Issue.ExportedNoPermission.Title"] = ("Exported components without a permission", "导出的组件未设权限"),
        ["S.Issue.ExportedNoPermission.Detail"] = (
            "{0} activities, services or receivers are exported without android:permission. Any application on the device can start them.",
            "{0} 个活动、服务或广播接收器被导出且未设置 android:permission，设备上的任意应用都可启动它们。"),
        ["S.Issue.MissingExported.Title"] = ("Explicit android:exported is missing", "缺少显式 android:exported"),
        ["S.Issue.MissingExported.Detail"] = (
            "{0} components rely on the default exported value. Android 12 and later require an explicit android:exported attribute when the component declares an intent filter.",
            "{0} 个组件依赖导出的默认值。Android 12 及更高版本要求声明了 intent-filter 的组件显式指定 android:exported。"),
        ["S.Issue.Cleartext.Title"] = ("Cleartext traffic permitted", "允许明文流量"),
        ["S.Issue.Cleartext.Detail"] = (
            "android:usesCleartextTraffic is true, so the application may send HTTP traffic without transport encryption.",
            "android:usesCleartextTraffic 为 true，应用可能发送未经传输加密的 HTTP 流量。"),
        ["S.Issue.ExtractNative.Title"] = ("Native libraries are extracted at install time", "安装时解压原生库"),
        ["S.Issue.ExtractNative.Detail"] = (
            "android:extractNativeLibs is true, which increases installed size compared with loading libraries directly from the APK.",
            "android:extractNativeLibs 为 true，与直接从 APK 加载相比会增大安装后占用。"),
        ["S.Issue.BackupDebug.Title"] = ("Backup enabled on a debuggable build", "可调试构建同时启用了备份"),
        ["S.Issue.BackupDebug.Detail"] = (
            "allowBackup and debuggable are both enabled, which permits extracting application data through ADB.",
            "allowBackup 与 debuggable 同时启用，可通过 ADB 提取应用数据。"),
        ["S.Issue.SharedUserId.Title"] = ("Shared user ID declared", "声明了共享用户 ID"),
        ["S.Issue.SharedUserId.Detail"] = (
            "android:sharedUserId is set to {0}. The attribute is deprecated and couples the package to other applications signed with the same key.",
            "android:sharedUserId 设为 {0}。该属性已废弃，并使该包与使用同一密钥签名的其他应用耦合。"),
        ["S.Issue.CertExpired.Title"] = ("Signing certificate has expired", "签名证书已过期"),
        ["S.Issue.CertExpired.Detail"] = (
            "{0} expired on {1}. Expiry does not invalidate an installed application, but new signatures should use a current certificate.",
            "{0} 已于 {1} 过期。过期不会使已安装应用失效，但新签名应使用有效期内的证书。"),
        ["S.Issue.CertNotYetValid.Title"] = ("Signing certificate is not yet valid", "签名证书尚未生效"),
        ["S.Issue.CertNotYetValid.Detail"] = (
            "{0} becomes valid on {1}.",
            "{0} 将于 {1} 生效。"),
        ["S.Issue.NoPermissions.Title"] = ("No permissions requested", "未请求任何权限"),
        ["S.Issue.NoPermissions.Detail"] = (
            "The manifest declares no uses-permission entries.",
            "清单未声明任何 uses-permission 条目。"),
        ["S.Issue.DangerousPermissions.Title"] = ("Dangerous permissions requested", "请求了危险权限"),
        ["S.Issue.DangerousPermissions.Detail"] = (
            "{0} of {1} declared permissions are runtime or special access permissions.",
            "{1} 项声明权限中有 {0} 项属于运行时权限或特殊访问权限。"),
        ["S.Issue.DexLimit.Title"] = ("DEX method limit exceeded", "DEX 方法数超限"),
        ["S.Issue.DexLimit.Detail"] = (
            "{0} declares {1:N0} methods, which exceeds the 65,536 reference limit of a single DEX file.",
            "{0} 声明了 {1:N0} 个方法，超过单个 DEX 文件 65,536 的引用上限。"),
        ["S.Issue.NoNative.Title"] = ("No native libraries", "无原生库"),
        ["S.Issue.NoNative.Detail"] = (
            "The APK contains no lib/<abi> directories, so it relies on the Android runtime for all code.",
            "该 APK 不含 lib/<abi> 目录，全部代码依赖 Android 运行时。"),
        ["S.Issue.UnsafeZip.Title"] = ("Unsafe ZIP entry path", "不安全的 ZIP 条目路径"),
        ["S.Issue.UnsafeZip.Detail"] = (
            "Entry '{0}' uses a path that escapes the extraction directory. Installing or unpacking this file may overwrite arbitrary files.",
            "条目 '{0}' 的路径越出解压目录。安装或解压该文件可能覆盖任意文件。"),
        ["S.Issue.ManifestUndecodable.Title"] = ("Manifest could not be decoded", "清单无法解码"),
        ["S.Issue.ManifestUndecodable.Detail"] = ("{0}", "{0}"),
        ["S.Issue.AnalysisNote.Title"] = ("Analysis note", "分析提示"),
        ["S.Issue.AnalysisNote.Detail"] = ("{0}", "{0}"),

        // Permission groups and common notes
        ["S.Group.Network"] = ("Network", "网络"),
        ["S.Group.Storage"] = ("Storage", "存储"),
        ["S.Group.Phone"] = ("Phone", "电话"),
        ["S.Group.Sms"] = ("SMS", "短信"),
        ["S.Group.Location"] = ("Location", "位置"),
        ["S.Group.Camera"] = ("Camera", "相机"),
        ["S.Group.Microphone"] = ("Microphone", "麦克风"),
        ["S.Group.Contacts"] = ("Contacts", "联系人"),
        ["S.Group.Calendars"] = ("Calendars", "日历"),
        ["S.Group.CallLogs"] = ("Call logs", "通话记录"),
        ["S.Group.System"] = ("System", "系统"),
        ["S.Group.Bluetooth"] = ("Bluetooth", "蓝牙"),
        ["S.Group.Notifications"] = ("Notifications", "通知"),
        ["S.Group.Battery"] = ("Affects battery", "影响电池"),
        ["S.Group.Nearby"] = ("Nearby devices", "附近设备"),
        ["S.Group.Special"] = ("Special access", "特殊访问"),
        ["S.Group.PackageManagement"] = ("Package management", "软件包管理"),
        ["S.Group.Activity"] = ("Activity recognition", "活动识别"),
        ["S.Group.Sensors"] = ("Body sensors", "身体传感器"),
        ["S.Group.Billing"] = ("In-app billing", "应用内结算"),
        ["S.Group.Messaging"] = ("Messaging", "消息推送"),
        ["S.Group.Advertising"] = ("Advertising", "广告"),
        ["S.Group.Licensing"] = ("Licensing", "许可校验"),
        ["S.Group.Referrer"] = ("Install referrer", "安装来源"),
        ["S.Note.Runtime13"] = ("Android 13 and later runtime permission", "Android 13 及更高版本的运行时权限"),
        ["S.Note.DrawOverlay"] = ("Draw over other applications", "在其他应用上层绘制"),
        ["S.Note.AllFiles"] = (
            "All files access; requires user opt-in and Play policy review",
            "访问所有文件；需要用户手动授权并通过 Play 政策审核"),
        ["S.Note.GranularMedia"] = (
            "Granular media permissions apply on Android 13 and later",
            "Android 13 及更高版本使用细粒度媒体权限"),
        ["S.Note.NoEffect11"] = ("No effect on Android 11 and later", "Android 11 及更高版本上无效"),
        ["S.Note.ModifySettings"] = ("Modify system settings", "修改系统设置"),
        ["S.Note.BackgroundLocation"] = (
            "Background location requires separate user grant",
            "后台位置需要用户单独授权"),
        ["S.Note.SignatureLevel"] = (
            "Signature level; not grantable to third-party applications",
            "签名级别权限，第三方应用无法获得"),
        ["S.Note.DeprecatedTasks"] = (
            "Deprecated since Android 5.0 (Lollipop); has no effect on current releases",
            "自 Android 5.0 (Lollipop) 起废弃，在当前版本上无效"),
        ["S.Note.UnknownPermission"] = ("unknown", "未知"),
        ["S.Note.NearbyPermission"] = (
            "Runtime permission; may be reported as neverForLocation",
            "运行时权限；可声明为 neverForLocation"),
        ["S.Note.PlayPolicy"] = (
            "Play policy restricts broad package visibility",
            "Play 政策限制广泛的软件包可见性"),
        ["S.Note.PlayPolicyPermission"] = (
            "Play policy restricts this permission",
            "Play 政策限制该权限"),
        ["S.Note.AdvertisingId"] = ("Advertising ID access", "广告 ID 访问"),
        ["S.Note.UsageAccess"] = ("Usage access must be granted in Settings", "使用情况访问需在系统设置中授权"),
        ["S.Note.DndAccess"] = ("Do Not Disturb access is granted in Settings", "勿扰访问需在系统设置中授权"),
        ["S.Note.FullScreen14"] = (
            "Android 14 restricts this to calling and alarm applications",
            "Android 14 起仅限通话与闹钟类应用使用"),
        ["S.Note.ExactAlarm14"] = ("Android 14 may deny by default", "Android 14 起可能默认拒绝"),
        ["S.Note.ExactAlarmRestricted"] = (
            "Restricted to alarm and calendar applications",
            "仅限闹钟与日历类应用使用"),
        ["S.Note.ForegroundTyped"] = ("Android 14 typed foreground service", "Android 14 前台服务类型"),
        ["S.Note.InstallUnknown"] = ("Install unknown applications", "安装未知来源应用"),

        // Columns for scheme table
        ["S.Column.Scheme"] = ("Scheme", "方案"),
        ["S.Column.Present"] = ("Present", "存在"),
        ["S.Column.Verified"] = ("Verified", "已校验"),
        ["S.Column.Digest"] = ("Digest", "摘要"),
        ["S.Column.SignatureAlgorithm"] = ("Signature algorithm", "签名算法"),
        ["S.Column.SdkRange"] = ("SDK range", "SDK 区间"),
        ["S.Column.Detail"] = ("Detail", "详情"),

        // Certificate card
        ["S.Cert.Issuer"] = ("Issuer", "签发者"),
        ["S.Cert.Serial"] = ("Serial number", "序列号"),
        ["S.Cert.PublicKey"] = ("Public key", "公钥"),
        ["S.Cert.SignatureAlgorithm"] = ("Certificate signature algorithm", "证书签名算法"),
        ["S.Cert.Sha1"] = ("SHA-1 fingerprint", "SHA-1 指纹"),
        ["S.Cert.Sha256"] = ("SHA-256 fingerprint", "SHA-256 指纹"),

        // Status bar
        ["S.Status.Ready"] = ("Ready", "就绪"),
        ["S.Status.Loaded"] = ("{0}  ·  {1:N0} entries  ·  analyzed in {2:0} ms", "{0}  ·  {1:N0} 个条目  ·  解析耗时 {2:0} 毫秒"),
        ["S.Status.Counts"] = ("{0:N0} components  ·  {1:N0} permissions  ·  {2:N0} entries", "{0:N0} 个组件  ·  {1:N0} 项权限  ·  {2:N0} 个条目"),
        ["S.Status.Clipboard"] = ("Copied to the clipboard.", "已复制到剪贴板。"),
        ["S.Status.Exported"] = ("Report exported to {0}", "报告已导出至 {0}"),

        // Dialogs
        ["S.Dialog.OpenTitle"] = ("Open an Android package", "打开 Android 安装包"),
        ["S.Dialog.ApkFiles"] = ("Android packages (*.apk)|*.apk|All files (*.*)|*.*", "Android 安装包 (*.apk)|*.apk|所有文件 (*.*)|*.*"),
        ["S.Dialog.ExportTitle"] = ("Export report", "导出报告"),
        ["S.Dialog.ExportFilter"] = ("Text report (*.txt)|*.txt|JSON report (*.json)|*.json", "文本报告 (*.txt)|*.txt|JSON 报告 (*.json)|*.json"),
        ["S.Dialog.ExportFailed"] = ("The report could not be saved", "无法保存报告"),
        ["S.Dialog.ClipboardBusy"] = ("The clipboard is currently used by another application.", "剪贴板正被其他程序占用。"),
        ["S.Dialog.RegisterTitle"] = ("Open with registration", "打开方式关联"),
        ["S.Dialog.RegisterFailed"] = ("Registration failed", "关联失败"),
        ["S.Dialog.Unexpected"] = (
            "x-apk-viewer encountered an unexpected error.\n\n{0}\n\nDetails were written to:\n{1}",
            "x-apk-viewer 发生意外错误。\n\n{0}\n\n详细信息已写入：\n{1}"),
    };

    private static readonly Dictionary<string, string> Alphabet = new(StringComparer.OrdinalIgnoreCase)    {
        ["S.Alpha.En"] = "English",
        ["S.Alpha.Zh"] = "中文",
    };

    public static Language Current { get; private set; } = Language.English;

    public static bool IsChinese => Current == Language.Chinese;

    /// <summary>Applies the language: an explicit English or Chinese value, or automatic detection.</summary>
    public static void Apply(string? setting)
    {
        switch (setting?.ToLowerInvariant())
        {
            case "en":
            case "english":
                Current = Language.English;
                break;
            case "zh":
            case "zh-cn":
            case "chinese":
                Current = Language.Chinese;
                break;
            default:
                Current = CultureInfo.CurrentUICulture.TwoLetterISOLanguageName
                    .Equals("zh", StringComparison.OrdinalIgnoreCase)
                    ? Language.Chinese
                    : Language.English;
                break;
        }
    }

    /// <summary>Returns the text for a key in the active language, and the key itself when missing.</summary>
    public static string L(string key)
    {
        if (!Table.TryGetValue(key, out (string En, string Zh) entry))
        {
            return key;
        }

        return IsChinese ? entry.Zh : entry.En;
    }

    public static string F(string key, params object?[] args)
    {
        string template = L(key);
        try
        {
            return string.Format(CultureInfo.CurrentCulture, template, args);
        }
        catch (FormatException)
        {
            return template;
        }
    }

    /// <summary>
    /// Translates an English literal produced elsewhere (report models or the
    /// analyzer) by looking the text up as the English side of the table. Unknown
    /// text is returned unchanged, so package data is never altered.
    /// </summary>
    public static string Phrase(string? text)
    {
        if (string.IsNullOrEmpty(text) || !IsChinese)
        {
            return text ?? string.Empty;
        }

        Dictionary<string, string> reverse = Reverse.Value;
        return reverse.TryGetValue(text, out string? translated) ? translated : text;
    }

    private static readonly Lazy<Dictionary<string, string>> Reverse = new(() =>
    {
        // Several keys intentionally share the same English text (a field label and a
        // status word, for example). Status and value keys take precedence so that a
        // dynamically produced word such as "Verified" reads as a state, not a label.
        static int Rank(string key) => key switch
        {
            _ when key.StartsWith("S.Status.", StringComparison.Ordinal) => 0,
            _ when key.StartsWith("S.Value.", StringComparison.Ordinal) => 1,
            _ when key.StartsWith("S.Kind.", StringComparison.Ordinal) => 2,
            _ when key.StartsWith("S.Category.", StringComparison.Ordinal) => 3,
            _ when key.StartsWith("S.Card.", StringComparison.Ordinal) => 4,
            _ when key.StartsWith("S.Field.", StringComparison.Ordinal) => 5,
            _ => 6,
        };

        var map = new Dictionary<string, string>(StringComparer.Ordinal);
        foreach ((string key, (string en, string zh)) in Table.OrderBy(pair => Rank(pair.Key)))
        {
            if (!map.ContainsKey(en))
            {
                map[en] = zh;
            }
        }

        return map;
    });

    public static string LanguageName(Language language) =>
        language == Language.Chinese ? Alphabet["S.Alpha.Zh"] : Alphabet["S.Alpha.En"];
}

/// <summary>Markup extension that resolves a localization key at XAML load time.</summary>
public sealed class TrExtension : System.Windows.Markup.MarkupExtension
{
    public TrExtension()
    {
    }

    public TrExtension(string key) => Key = key;

    public string Key { get; set; } = string.Empty;

    public override object ProvideValue(IServiceProvider serviceProvider) => S.L(Key);
}
