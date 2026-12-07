namespace XApkViewer.Apk;

/// <summary>
/// Curated protection level and group data for the permissions most commonly
/// declared by Android applications. Unknown permissions are reported verbatim
/// as declared, without an inferred protection level.
/// </summary>
internal static class KnownPermissions
{
    private static readonly Dictionary<string, (string Protection, string Group, string? Note)> Table =
        new(StringComparer.Ordinal)
        {
            ["INTERNET"] = ("normal", "Network", null),
            ["ACCESS_NETWORK_STATE"] = ("normal", "Network", null),
            ["ACCESS_WIFI_STATE"] = ("normal", "Network", null),
            ["CHANGE_WIFI_STATE"] = ("normal", "Network", null),
            ["CHANGE_NETWORK_STATE"] = ("normal", "Network", null),
            ["CHANGE_WIFI_MULTICAST_STATE"] = ("normal", "Network", null),
            ["ACCESS_LOCATION_EXTRA_COMMANDS"] = ("normal", "Location", null),
            ["BLUETOOTH"] = ("normal", "Bluetooth", null),
            ["BLUETOOTH_ADMIN"] = ("normal", "Bluetooth", null),
            ["BLUETOOTH_SCAN"] = ("dangerous", "Nearby devices", "Runtime permission; may be reported as neverForLocation"),
            ["BLUETOOTH_CONNECT"] = ("dangerous", "Nearby devices", null),
            ["BLUETOOTH_ADVERTISE"] = ("dangerous", "Nearby devices", null),
            ["NFC"] = ("normal", "Network", null),
            ["VIBRATE"] = ("normal", "Affects battery", null),
            ["WAKE_LOCK"] = ("normal", "Affects battery", null),
            ["FLASHLIGHT"] = ("normal", "Camera", null),
            ["CAMERA"] = ("dangerous", "Camera", null),
            ["RECORD_AUDIO"] = ("dangerous", "Microphone", null),
            ["MODIFY_AUDIO_SETTINGS"] = ("normal", "Microphone", null),
            ["READ_CONTACTS"] = ("dangerous", "Contacts", null),
            ["WRITE_CONTACTS"] = ("dangerous", "Contacts", null),
            ["GET_ACCOUNTS"] = ("dangerous", "Contacts", null),
            ["READ_CALENDAR"] = ("dangerous", "Calendars", null),
            ["WRITE_CALENDAR"] = ("dangerous", "Calendars", null),
            ["READ_CALL_LOG"] = ("dangerous", "Call logs", null),
            ["WRITE_CALL_LOG"] = ("dangerous", "Call logs", null),
            ["PROCESS_OUTGOING_CALLS"] = ("dangerous", "Phone", null),
            ["CALL_PHONE"] = ("dangerous", "Phone", null),
            ["READ_PHONE_STATE"] = ("dangerous", "Phone", null),
            ["READ_PHONE_NUMBERS"] = ("dangerous", "Phone", null),
            ["ANSWER_PHONE_CALLS"] = ("dangerous", "Phone", null),
            ["ADD_VOICEMAIL"] = ("dangerous", "Phone", null),
            ["USE_SIP"] = ("dangerous", "Phone", null),
            ["READ_SMS"] = ("dangerous", "SMS", null),
            ["RECEIVE_SMS"] = ("dangerous", "SMS", null),
            ["SEND_SMS"] = ("dangerous", "SMS", null),
            ["RECEIVE_MMS"] = ("dangerous", "SMS", null),
            ["RECEIVE_WAP_PUSH"] = ("dangerous", "SMS", null),
            ["READ_EXTERNAL_STORAGE"] = ("dangerous", "Storage", "Granular media permissions apply on Android 13 and later"),
            ["WRITE_EXTERNAL_STORAGE"] = ("dangerous", "Storage", "No effect on Android 11 and later"),
            ["READ_MEDIA_IMAGES"] = ("dangerous", "Storage", "Android 13 and later"),
            ["READ_MEDIA_VIDEO"] = ("dangerous", "Storage", "Android 13 and later"),
            ["READ_MEDIA_AUDIO"] = ("dangerous", "Storage", "Android 13 and later"),
            ["READ_MEDIA_VISUAL_USER_SELECTED"] = ("dangerous", "Storage", "Android 14 and later"),
            ["MANAGE_EXTERNAL_STORAGE"] = ("special", "Special access", "All files access; requires user opt-in and Play policy review"),
            ["ACCESS_MEDIA_LOCATION"] = ("dangerous", "Storage", null),
            ["BODY_SENSORS"] = ("dangerous", "Body sensors", null),
            ["ACTIVITY_RECOGNITION"] = ("dangerous", "Activity recognition", null),
            ["ACCESS_FINE_LOCATION"] = ("dangerous", "Location", null),
            ["ACCESS_COARSE_LOCATION"] = ("dangerous", "Location", null),
            ["ACCESS_BACKGROUND_LOCATION"] = ("dangerous", "Location", "Background location requires separate user grant"),
            ["SYSTEM_ALERT_WINDOW"] = ("special", "Special access", "Draw over other applications"),
            ["WRITE_SETTINGS"] = ("special", "Special access", "Modify system settings"),
            ["REQUEST_INSTALL_PACKAGES"] = ("special", "Special access", "Install unknown applications"),
            ["REQUEST_DELETE_PACKAGES"] = ("normal", "Package management", null),
            ["QUERY_ALL_PACKAGES"] = ("normal", "Package management", "Play policy restricts broad package visibility"),
            ["PACKAGE_USAGE_STATS"] = ("special", "Special access", "Usage access must be granted in Settings"),
            ["ACCESS_NOTIFICATION_POLICY"] = ("normal", "Special access", "Do Not Disturb access is granted in Settings"),
            ["POST_NOTIFICATIONS"] = ("dangerous", "Notifications", "Android 13 and later runtime permission"),
            ["USE_FULL_SCREEN_INTENT"] = ("normal", "Notifications", "Android 14 restricts this to calling and alarm applications"),
            ["SCHEDULE_EXACT_ALARM"] = ("normal", "Notifications", "Android 14 may deny by default"),
            ["USE_EXACT_ALARM"] = ("normal", "Notifications", "Restricted to alarm and calendar applications"),
            ["FOREGROUND_SERVICE"] = ("normal", "System", null),
            ["FOREGROUND_SERVICE_LOCATION"] = ("normal", "System", "Android 14 typed foreground service"),
            ["FOREGROUND_SERVICE_MICROPHONE"] = ("normal", "System", "Android 14 typed foreground service"),
            ["FOREGROUND_SERVICE_CAMERA"] = ("normal", "System", "Android 14 typed foreground service"),
            ["FOREGROUND_SERVICE_DATA_SYNC"] = ("normal", "System", "Android 14 typed foreground service"),
            ["FOREGROUND_SERVICE_MEDIA_PLAYBACK"] = ("normal", "System", "Android 14 typed foreground service"),
            ["FOREGROUND_SERVICE_CONNECTED_DEVICE"] = ("normal", "System", "Android 14 typed foreground service"),
            ["RECEIVE_BOOT_COMPLETED"] = ("normal", "System", null),
            ["KILL_BACKGROUND_PROCESSES"] = ("normal", "System", null),
            ["GET_TASKS"] = ("normal", "System", "Deprecated since Android 5.0 (Lollipop); has no effect on current releases"),
            ["REORDER_TASKS"] = ("normal", "System", null),
            ["SET_WALLPAPER"] = ("normal", "System", null),
            ["EXPAND_STATUS_BAR"] = ("normal", "System", null),
            ["DISABLE_KEYGUARD"] = ("normal", "System", null),
            ["REQUEST_IGNORE_BATTERY_OPTIMIZATIONS"] = ("special", "Special access", "Play policy restricts this permission"),
            ["WRITE_SECURE_SETTINGS"] = ("signature", "System", "Signature level; not grantable to third-party applications"),
            ["READ_LOGS"] = ("signature", "System", "Signature level; not grantable to third-party applications"),
            ["BIND_ACCESSIBILITY_SERVICE"] = ("signature", "System", null),
            ["BIND_DEVICE_ADMIN"] = ("signature", "System", null),
            ["BIND_NOTIFICATION_LISTENER_SERVICE"] = ("signature", "System", null),
            ["BIND_VPN_SERVICE"] = ("signature", "System", null),
            ["BILLING"] = ("normal", "In-app billing", null),
            ["com.android.vending.BILLING"] = ("normal", "In-app billing", null),
            ["com.google.android.c2dm.permission.RECEIVE"] = ("normal", "Messaging", null),
            ["com.google.android.gms.permission.AD_ID"] = ("normal", "Advertising", "Advertising ID access"),
            ["com.android.vending.CHECK_LICENSE"] = ("normal", "Licensing", null),
            ["com.google.android.finsky.permission.BIND_GET_INSTALL_REFERRER_SERVICE"] = ("normal", "Install referrer", null),
        };

    public static (string Protection, string Group, string? Note) Lookup(string name)
    {
        string shortName = name.StartsWith("android.permission.", StringComparison.Ordinal)
            ? name["android.permission.".Length..]
            : name;

        return Table.TryGetValue(shortName, out (string Protection, string Group, string? Note) entry)
            ? entry
            : ("unknown", "unknown", null);
    }
}
