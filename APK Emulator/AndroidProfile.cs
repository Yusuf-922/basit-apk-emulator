using System.Linq;

internal enum AndroidStore { Empty, FDroid, GooglePlay }

internal sealed class AndroidProfile
{
    public static readonly AndroidProfile Android15 = new AndroidProfile(15, "Basit_APK_35", "android-35",
        2560, 2560, "launcher-settings.txt", "sdcard-");
    public static readonly AndroidProfile Android16 = new AndroidProfile(16, "Basit_APK_36", "android-36",
        2560, 3072, "launcher-settings-36.txt", "sdcard-36-");
    public static readonly AndroidProfile Android17 = new AndroidProfile(17, "Basit_APK_37_AOSP", "android-37.0",
        4096, 4096, "launcher-settings-37.txt", "sdcard-37-aosp-");
    public static readonly AndroidProfile[] Versions = { Android15, Android16, Android17 };
    private static readonly AndroidProfile[] FDroidProfiles = Versions.Select(profile => new AndroidProfile(
        profile.Version, profile.Device + "_FDroid", profile.Target, profile.MinimumRam, profile.DefaultRam,
        profile.SettingsFile, profile.CardPrefix + "fdroid-", AndroidStore.FDroid)).ToArray();
    private static readonly AndroidProfile[] PlayProfiles =
    {
        new AndroidProfile(15, "Basit_APK_35_Play", "android-35", 2560, 2560,
            Android15.SettingsFile, "sdcard-35-play-", AndroidStore.GooglePlay),
        new AndroidProfile(16, "Basit_APK_36_Play", "android-36", 2560, 3072,
            Android16.SettingsFile, "sdcard-36-play-", AndroidStore.GooglePlay),
        new AndroidProfile(17, "Basit_APK_37", "android-37.0", 4096, 4096,
            Android17.SettingsFile, "sdcard-37-", AndroidStore.GooglePlay)
    };
    public static readonly AndroidProfile[] Available = Versions.Concat(FDroidProfiles).Concat(PlayProfiles).ToArray();

    public readonly int Version, MinimumRam, DefaultRam;
    public readonly string Device, Target, SettingsFile, CardPrefix;
    public readonly AndroidStore Store;
    public string VersionName { get { return "Android " + Version; } }
    public string Name
    {
        get { return VersionName + " · " + (Store == AndroidStore.GooglePlay ? "Google Play" :
            Store == AndroidStore.FDroid ? "F-Droid" : "Boş"); }
    }
    public string Tag { get { return Store == AndroidStore.GooglePlay ? "google_apis_playstore" : "default"; } }
    public string Image { get { return @"system-images\" + Target + "\\" + Tag + @"\x86_64\"; } }

    private AndroidProfile(int version, string device, string target, int minimumRam, int defaultRam,
        string settingsFile, string cardPrefix, AndroidStore store = AndroidStore.Empty)
    {
        Version = version;
        Device = device;
        Target = target;
        MinimumRam = minimumRam;
        DefaultRam = defaultRam;
        SettingsFile = settingsFile;
        CardPrefix = cardPrefix;
        Store = store;
    }

    public AndroidProfile WithStore(AndroidStore store)
    {
        return Available.Single(profile => profile.Version == Version && profile.Store == store);
    }

    public override string ToString() { return VersionName; }
}
