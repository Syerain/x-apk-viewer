using System.Globalization;
using XApkViewer.Models;

namespace XApkViewer.Apk;

/// <summary>
/// Converts the decoded binary AndroidManifest.xml tree into the strongly typed
/// manifest model used by the report and the user interface.
/// </summary>
internal static class ManifestParser
{
    public static ManifestInfo Parse(AxmlDocument document, ResourceTable? resources)
    {
        AxmlNode? root = document.Root;
        if (root is null)
        {
            throw new InvalidDataException("The manifest contains no root element.");
        }

        var info = new ManifestInfo
        {
            PackageName = GetString(root, "package") ?? string.Empty,
            ManifestXml = document.ToXml(),
        };

        info.VersionCodeMajor = GetInt(root, "versionCodeMajor") ?? 0;
        int? versionCode = GetInt(root, "versionCode");
        info.VersionCode = CombineVersionCode(versionCode ?? 0, info.VersionCodeMajor);
        info.VersionName = GetString(root, "versionName") ?? string.Empty;
        info.InstallLocation = DescribeInstallLocation(root.Attr("installLocation"));
        info.SharedUserId = GetString(root, "sharedUserId");
        info.SharedUserLabel = GetString(root, "sharedUserLabel");
        info.CompileSdkVersion = root.Attr("compileSdkVersion") ?? root.Attr("compileSdkVersionCodename");
        info.CompileSdkCodename = root.Attr("compileSdkVersionCodename");
        info.PlatformBuildVersionCode = root.Attr("platformBuildVersionCode");
        info.PlatformBuildVersionName = root.Attr("platformBuildVersionName");
        info.Split = GetString(root, "split");
        info.ConfigForSplit = GetString(root, "configForSplit");
        info.RequiredSplitTypes = GetString(root, "requiredSplitTypes");
        info.IsFeatureSplit = string.Equals(GetString(root, "isFeatureSplit"), "true", StringComparison.OrdinalIgnoreCase)
                              || string.Equals(GetString(root, "isSplitRequired"), "true", StringComparison.OrdinalIgnoreCase);

        foreach (AxmlAttribute attribute in root.Attributes)
        {
            if (string.Equals(attribute.Name, "package", StringComparison.Ordinal))
            {
                info.RootAttributes.Add(new Field("package", attribute.DisplayValue));
                continue;
            }

            info.RootAttributes.Add(DescribeAttribute(attribute, resources));
        }

        foreach (AxmlNode sdk in root.Elements("uses-sdk"))
        {
            info.MinSdk = GetInt(sdk, "minSdkVersion");
            info.TargetSdk = GetInt(sdk, "targetSdkVersion");
            info.MaxSdk = GetInt(sdk, "maxSdkVersion");

            if (info.MinSdk is null)
            {
                string? codename = GetString(sdk, "minSdkVersion");
                if (!string.IsNullOrWhiteSpace(codename) && !int.TryParse(codename, out _))
                {
                    info.MinSdkCodename = codename;
                    info.MinSdk = ApiLevels.FromCodename(codename);
                }
            }

            if (info.TargetSdk is null)
            {
                string? codename = GetString(sdk, "targetSdkVersion");
                if (!string.IsNullOrWhiteSpace(codename) && !int.TryParse(codename, out _))
                {
                    info.TargetSdkCodename = codename;
                    info.TargetSdk = ApiLevels.FromCodename(codename);
                }
            }

            foreach (AxmlAttribute attribute in sdk.Attributes)
            {
                info.SdkAttributes.Add(DescribeAttribute(attribute, resources));
            }
        }

        foreach (AxmlNode application in root.Elements("application"))
        {
            ParseApplication(application, info, resources);
        }

        foreach (AxmlNode permission in root.Elements("uses-permission"))
        {
            AddPermission(info, permission, false);
        }

        foreach (AxmlNode permission in root.Elements("uses-permission-sdk-23"))
        {
            AddPermission(info, permission, false);
        }

        foreach (AxmlNode permission in root.Elements("uses-permission-sdk-m"))
        {
            AddPermission(info, permission, false);
        }

        foreach (AxmlNode permission in root.Elements("permission"))
        {
            string? name = GetString(permission, "name");
            if (string.IsNullOrWhiteSpace(name))
            {
                continue;
            }

            info.PermissionDefinitions.Add(new PermissionInfo
            {
                Name = name!,
                Protection = DescribeProtectionLevel(GetInt(permission, "protectionLevel")),
                Group = GetString(permission, "permissionGroup") ?? "unknown",
                IsCustomDefinition = true,
            });
        }

        foreach (AxmlNode feature in root.Elements("uses-feature"))
        {
            string? name = GetString(feature, "name");
            string? glEs = GetString(feature, "glEsVersion");
            if (string.IsNullOrWhiteSpace(name) && string.IsNullOrWhiteSpace(glEs))
            {
                continue;
            }

            info.Features.Add(new FeatureInfo
            {
                Name = string.IsNullOrWhiteSpace(name) ? "OpenGL ES" : name!,
                Required = GetString(feature, "required") ?? "true",
                Version = GetString(feature, "version"),
                GlEsVersion = glEs is null ? null : DescribeGlEsVersion(glEs),
            });
        }

        foreach (AxmlNode library in root.Elements("uses-library"))
        {
            info.Libraries.Add(new LibraryInfo
            {
                Name = GetString(library, "name") ?? string.Empty,
                Required = !string.Equals(GetString(library, "required"), "false", StringComparison.OrdinalIgnoreCase),
                IsNative = false,
            });
        }

        foreach (AxmlNode library in root.Elements("uses-native-library"))
        {
            info.Libraries.Add(new LibraryInfo
            {
                Name = GetString(library, "name") ?? string.Empty,
                Required = !string.Equals(GetString(library, "required"), "false", StringComparison.OrdinalIgnoreCase),
                IsNative = true,
            });
        }

        foreach (AxmlNode screens in root.Elements("supports-screens"))
        {
            foreach (AxmlAttribute attribute in screens.Attributes)
            {
                info.ScreenAttributes.Add(DescribeAttribute(attribute, resources));
            }
        }

        foreach (AxmlNode config in root.Elements("uses-configuration"))
        {
            foreach (AxmlAttribute attribute in config.Attributes)
            {
                info.ScreenAttributes.Add(new Field("uses-configuration / " + attribute.Name, attribute.DisplayValue));
            }
        }

        foreach (AxmlNode texture in root.Elements("supports-gl-texture"))
        {
            info.ScreenAttributes.Add(new Field("supports-gl-texture", GetString(texture, "name") ?? "declared"));
        }

        foreach (AxmlNode screen in root.Elements("compatible-screens"))
        {
            int count = screen.Elements("screen").Count();
            info.ScreenAttributes.Add(new Field("compatible-screens", count + " screen size/density pairs declared"));
        }

        return info;
    }

    private static void ParseApplication(AxmlNode application, ManifestInfo info, ResourceTable? resources)
    {
        info.LabelRaw = application.Attr("label");
        info.Label = ResolveValue(application.FindAttribute("label"), resources);
        info.IconRaw = application.Attr("icon");
        info.RoundIconRaw = application.Attr("roundIcon");

        info.IconPath = ResolveAssetPath(application.FindAttribute("icon"), resources);
        info.RoundIconPath = ResolveAssetPath(application.FindAttribute("roundIcon"), resources);

        AxmlAttribute? iconAttribute = application.FindAttribute("icon");
        if (iconAttribute is not null && iconAttribute.ValueType == ResValueType.Reference)
        {
            info.IconResourceId = iconAttribute.Data;
        }

        AxmlAttribute? roundIconAttribute = application.FindAttribute("roundIcon");
        if (roundIconAttribute is not null && roundIconAttribute.ValueType == ResValueType.Reference)
        {
            info.RoundIconResourceId = roundIconAttribute.Data;
        }

        info.Debuggable = GetBool(application, "debuggable");
        info.AllowBackup = GetBool(application, "allowBackup");
        info.TestOnly = GetBool(application, "testOnly");
        info.ExtractNativeLibs = GetBool(application, "extractNativeLibs");
        info.SupportsRtl = GetBool(application, "supportsRtl");
        info.UsesCleartextTraffic = GetBool(application, "usesCleartextTraffic");
        info.RequestLegacyExternalStorage = GetBool(application, "requestLegacyExternalStorage");
        info.HardwareAccelerated = GetBool(application, "hardwareAccelerated");
        info.LargeHeap = GetBool(application, "largeHeap");
        info.Theme = application.Attr("theme");
        info.BackupAgent = GetString(application, "backupAgent");
        info.NetworkSecurityConfig = GetString(application, "networkSecurityConfig");
        info.AppComponentFactory = GetString(application, "appComponentFactory");
        info.Process = GetString(application, "process");

        foreach (AxmlAttribute attribute in application.Attributes)
        {
            info.ApplicationAttributes.Add(DescribeAttribute(attribute, resources));
        }

        foreach (AxmlNode metaData in application.Elements("meta-data"))
        {
            string name = GetString(metaData, "name") ?? "(unnamed)";
            string value = ResolveValue(metaData.FindAttribute("value"), resources)
                           ?? GetString(metaData, "resource")
                           ?? string.Empty;
            info.MetaData.Add(new Field(name, value));
        }

        foreach (AxmlNode node in application.Descendants("activity"))
        {
            info.Components.Add(ParseComponent(node, "Activity", info.PackageName, resources));
        }

        foreach (AxmlNode node in application.Descendants("activity-alias"))
        {
            info.Components.Add(ParseComponent(node, "Activity alias", info.PackageName, resources));
        }

        foreach (AxmlNode node in application.Descendants("service"))
        {
            info.Components.Add(ParseComponent(node, "Service", info.PackageName, resources));
        }

        foreach (AxmlNode node in application.Descendants("receiver"))
        {
            info.Components.Add(ParseComponent(node, "Receiver", info.PackageName, resources));
        }

        foreach (AxmlNode node in application.Descendants("provider"))
        {
            info.Components.Add(ParseComponent(node, "Provider", info.PackageName, resources));
        }
    }

    private static ComponentInfo ParseComponent(AxmlNode node, string kind, string packageName, ResourceTable? resources)
    {
        string rawName = GetString(node, "name") ?? string.Empty;
        var component = new ComponentInfo
        {
            Kind = kind,
            Name = QualifyName(rawName, packageName),
            Permission = GetString(node, "permission"),
            LaunchMode = DescribeLaunchMode(GetString(node, "launchMode")),
            Process = GetString(node, "process"),
            TargetActivity = GetString(node, "targetActivity"),
            Authorities = GetString(node, "authorities"),
            ScreenOrientation = DescribeOrientation(GetString(node, "screenOrientation")),
        };

        foreach (AxmlNode filter in node.Elements("intent-filter"))
        {
            var intentFilter = new IntentFilterInfo
            {
                Priority = GetInt(filter, "priority") ?? 0,
                AutoVerify = string.Equals(GetString(filter, "autoVerify"), "true", StringComparison.OrdinalIgnoreCase),
            };

            foreach (AxmlNode action in filter.Elements("action"))
            {
                string? name = GetString(action, "name");
                if (name is not null)
                {
                    intentFilter.Actions.Add(name);
                }
            }

            foreach (AxmlNode category in filter.Elements("category"))
            {
                string? name = GetString(category, "name");
                if (name is not null)
                {
                    intentFilter.Categories.Add(name);
                }
            }

            foreach (AxmlNode data in filter.Elements("data"))
            {
                string? scheme = GetString(data, "scheme");
                string? mimeType = GetString(data, "mimeType");
                if (scheme is not null && !intentFilter.DataSchemes.Contains(scheme))
                {
                    intentFilter.DataSchemes.Add(scheme);
                }

                if (mimeType is not null && !intentFilter.MimeTypes.Contains(mimeType))
                {
                    intentFilter.MimeTypes.Add(mimeType);
                }
            }

            component.IntentFilters.Add(intentFilter);
        }

        bool hasLauncherAction = component.IntentFilters.Any(f =>
            f.Actions.Contains("android.intent.action.MAIN")
            && (f.Categories.Contains("android.intent.category.LAUNCHER")
                || f.Categories.Contains("android.intent.category.LEANBACK_LAUNCHER")));
        component.IsLauncher = hasLauncherAction;

        bool? exported = GetBool(node, "exported");
        if (exported is not null)
        {
            component.Exported = exported.Value ? "true" : "false";
        }
        else if (kind is "Provider")
        {
            component.Exported = "false";
            component.ExportedIsDefault = true;
        }
        else
        {
            bool implied = component.IntentFilters.Count > 0;
            component.Exported = implied ? "true" : "false";
            component.ExportedIsDefault = true;
        }

        string? enabled = GetString(node, "enabled");
        if (enabled is not null)
        {
            component.Enabled = enabled;
        }

        return component;
    }

    private static void AddPermission(ManifestInfo info, AxmlNode node, bool custom)
    {
        string? name = GetString(node, "name");
        if (string.IsNullOrWhiteSpace(name))
        {
            return;
        }

        if (info.Permissions.Any(p => string.Equals(p.Name, name, StringComparison.Ordinal)))
        {
            return;
        }

        (string protection, string group, string? note) = KnownPermissions.Lookup(name!);
        info.Permissions.Add(new PermissionInfo
        {
            Name = name!,
            Protection = protection,
            Group = group,
            MaxSdk = GetString(node, "maxSdkVersion"),
            IsCustomDefinition = custom,
            Note = note,
        });
    }

    private static List<Field> BuildFields(IEnumerable<AxmlAttribute> attributes, ResourceTable? resources) =>
        attributes.Select(a => DescribeAttribute(a, resources)).ToList();

    private static Field DescribeAttribute(AxmlAttribute attribute, ResourceTable? resources)
    {
        string name = attribute.Name;
        if (attribute.Namespace.EndsWith("android", StringComparison.Ordinal))
        {
            name = "android:" + name;
        }

        string value = attribute.DisplayValue;
        string? note = null;

        if (attribute.ValueType == ResValueType.Reference)
        {
            string? resolved = resources?.ResolveString(attribute.Data);
            if (!string.IsNullOrWhiteSpace(resolved) && resolved != value)
            {
                note = resolved;
            }
        }
        else if (attribute.ValueType == ResValueType.String && value.StartsWith("@", StringComparison.Ordinal))
        {
            note = "unresolved reference";
        }

        return new Field(name, value, note);
    }

    private static string? ResolveValue(AxmlAttribute? attribute, ResourceTable? resources)
    {
        if (attribute is null)
        {
            return null;
        }

        if (attribute.ValueType is ResValueType.Reference or ResValueType.DynamicReference)
        {
            string? resolved = resources?.ResolveString(attribute.Data);
            if (!string.IsNullOrWhiteSpace(resolved))
            {
                return resolved;
            }
        }

        return attribute.DisplayValue;
    }

    private static string? ResolveAssetPath(AxmlAttribute? attribute, ResourceTable? resources)
    {
        if (attribute is null)
        {
            return null;
        }

        if (attribute.ValueType is ResValueType.Reference or ResValueType.DynamicReference)
        {
            return resources?.ResolveBestRasterPath(attribute.Data)
                   ?? resources?.ResolveString(attribute.Data);
        }

        return attribute.DisplayValue;
    }

    private static string? GetString(AxmlNode node, string name)
    {
        AxmlAttribute? attribute = node.FindAttribute(name);
        if (attribute is null)
        {
            return null;
        }

        if (attribute.ValueType == ResValueType.String)
        {
            return attribute.StringValue;
        }

        return attribute.DisplayValue;
    }

    private static int? GetInt(AxmlNode node, string name)
    {
        AxmlAttribute? attribute = node.FindAttribute(name);
        if (attribute is null)
        {
            return null;
        }

        if (attribute.ValueType is ResValueType.IntDec or ResValueType.IntHex)
        {
            return attribute.Data;
        }

        if (int.TryParse(attribute.DisplayValue, NumberStyles.Integer, CultureInfo.InvariantCulture, out int value))
        {
            return value;
        }

        return null;
    }

    private static bool? GetBool(AxmlNode node, string name)
    {
        AxmlAttribute? attribute = node.FindAttribute(name);
        if (attribute is null)
        {
            return null;
        }

        if (attribute.ValueType == ResValueType.IntBoolean)
        {
            return attribute.Data != 0;
        }

        if (bool.TryParse(attribute.DisplayValue, out bool value))
        {
            return value;
        }

        return null;
    }

    private static string QualifyName(string name, string packageName)
    {
        if (string.IsNullOrEmpty(name))
        {
            return name;
        }

        if (name.StartsWith('.'))
        {
            return packageName + name;
        }

        if (!name.Contains('.', StringComparison.Ordinal) && !string.IsNullOrEmpty(packageName))
        {
            return packageName + "." + name;
        }

        return name;
    }

    private static long CombineVersionCode(int versionCode, int versionCodeMajor) =>
        ((long)versionCodeMajor << 32) | (uint)versionCode;

    private static string? DescribeInstallLocation(string? raw)
    {
        if (string.IsNullOrWhiteSpace(raw))
        {
            return null;
        }

        if (int.TryParse(raw, NumberStyles.Integer, CultureInfo.InvariantCulture, out int value))
        {
            return value switch
            {
                0 => "auto",
                1 => "internalOnly",
                2 => "preferExternal",
                _ => raw,
            };
        }

        return raw;
    }

    private static string? DescribeLaunchMode(string? raw)
    {
        if (string.IsNullOrWhiteSpace(raw))
        {
            return null;
        }

        if (int.TryParse(raw, NumberStyles.Integer, CultureInfo.InvariantCulture, out int value))
        {
            return value switch
            {
                0 => "standard",
                1 => "singleTop",
                2 => "singleTask",
                3 => "singleInstance",
                4 => "singleInstancePerTask",
                _ => raw,
            };
        }

        return raw;
    }

    private static string? DescribeOrientation(string? raw)
    {
        if (string.IsNullOrWhiteSpace(raw))
        {
            return null;
        }

        if (int.TryParse(raw, NumberStyles.Integer, CultureInfo.InvariantCulture, out int value))
        {
            return value switch
            {
                -1 => "unspecified",
                0 => "landscape",
                1 => "portrait",
                2 => "user",
                3 => "behind",
                4 => "sensor",
                5 => "nosensor",
                6 => "sensorLandscape",
                7 => "sensorPortrait",
                8 => "reverseLandscape",
                9 => "reversePortrait",
                10 => "fullSensor",
                11 => "userLandscape",
                12 => "userPortrait",
                13 => "fullUser",
                14 => "locked",
                _ => raw,
            };
        }

        return raw;
    }

    private static string DescribeGlEsVersion(string raw)    {
        if (raw.StartsWith("0x", StringComparison.OrdinalIgnoreCase)
            && int.TryParse(raw[2..], NumberStyles.HexNumber, CultureInfo.InvariantCulture, out int packed))
        {
            return $"{packed >> 16}.{packed & 0xFFFF}";
        }

        return raw;
    }

    internal static string DescribeProtectionLevel(int? raw)
    {
        if (raw is null)
        {
            return "normal";
        }

        int value = raw.Value;
        int baseLevel = value & 0x0F;
        var parts = new List<string>
        {
            baseLevel switch
            {
                0 => "normal",
                1 => "dangerous",
                2 => "signature",
                3 => "signatureOrSystem",
                _ => "0x" + baseLevel.ToString("x"),
            },
        };

        (int Flag, string Name)[] flags =
        {
            (0x10, "system"),
            (0x20, "development"),
            (0x40, "appop"),
            (0x80, "pre23"),
            (0x100, "installer"),
            (0x200, "verifier"),
            (0x400, "preinstalled"),
            (0x800, "setup"),
            (0x1000, "instant"),
            (0x2000, "runtime"),
            (0x4000, "oem"),
            (0x8000, "vendorPrivileged"),
            (0x10000, "textClassifier"),
            (0x20000, "wellKnownSigner"),
            (0x40000, "reviewed"),
        };

        foreach ((int flag, string name) in flags)
        {
            if ((value & flag) != 0)
            {
                parts.Add(name);
            }
        }

        return string.Join("|", parts);
    }
}
