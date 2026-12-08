using System;
using System.Diagnostics;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Net;
using System.Net.Sockets;
using System.Runtime.InteropServices;
using System.Text;
using System.Text.RegularExpressions;
using System.Threading;

internal static class Android
{
    private const int Port = 5580;
    private static readonly string Serial = "emulator-" + Port;
    private static readonly string Root = ShortPath(Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "BasitApkEmulator"));
    private static readonly string AvdHome = Path.Combine(Root, "avd");
    private static readonly string Adb = Path.Combine(Root, "platform-tools", "adb.exe");
    private static readonly string Aapt = Path.Combine(Root, "aapt2.exe");
    private static readonly string Emulator = Path.Combine(Root, "emulator", "emulator.exe");
    private static readonly string Log = Path.Combine(Root, "emulator.log");
    private const string ToolsPackage = "com.basitapk.tools";
    private static readonly string BundledApps = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "Uygulamalar");
    private static readonly string ToolsApk = Path.Combine(BundledApps, "APK-Araclari.apk");
    private static readonly string FDroidApk = Path.Combine(BundledApps, "F-Droid.apk");

    [DllImport("kernel32.dll", CharSet = CharSet.Unicode)]
    private static extern uint GetShortPathName(string path, StringBuilder output, int length);

    private static string ShortPath(string path)
    {
        var output = new StringBuilder(32768);
        uint length = GetShortPathName(path, output, output.Capacity);
        return length > 0 && length < output.Capacity ? output.ToString() : path;
    }

    private static ProcessStartInfo Tool(string path, string arguments)
    {
        var info = new ProcessStartInfo(path, arguments)
        {
            UseShellExecute = false,
            CreateNoWindow = true,
            RedirectStandardOutput = true,
            RedirectStandardError = true,
            StandardOutputEncoding = Encoding.UTF8,
            StandardErrorEncoding = Encoding.UTF8
        };
        info.EnvironmentVariables["ANDROID_HOME"] = Root;
        info.EnvironmentVariables["ANDROID_SDK_ROOT"] = Root;
        info.EnvironmentVariables["ANDROID_AVD_HOME"] = AvdHome;
        return info;
    }

    private static string Run(string path, string arguments, int timeout = 15000, bool check = true)
    {
        using (var process = Process.Start(Tool(path, arguments)))
        {
            var output = process.StandardOutput.ReadToEndAsync();
            var errors = process.StandardError.ReadToEndAsync();
            if (!process.WaitForExit(timeout))
            {
                if (!process.HasExited) process.Kill();
                throw new TimeoutException(Path.GetFileName(path) + " zamanında yanıt vermedi.");
            }
            var result = (output.GetAwaiter().GetResult() + "\n" + errors.GetAwaiter().GetResult()).Trim();
            if (check && process.ExitCode != 0)
                throw new InvalidOperationException(result.Length == 0 ? "Android aracı hata verdi." : result);
            return result;
        }
    }

    private static void EnsureDevice(AndroidProfile profile)
    {
        if (!AndroidProfile.Available.Contains(profile))
            throw new InvalidOperationException("Bu sanal cihaz başlatıcıda kullanılmıyor.");
        if (!new[] { Emulator, Adb, Aapt, Path.Combine(Root, profile.Image, "system.img") }.All(File.Exists))
            throw new InvalidOperationException(profile.Name + " çalışma dosyaları eksik. Kurulum.ps1 dosyasını çalıştır.");

        var directory = Path.Combine(AvdHome, profile.Device + ".avd");
        Directory.CreateDirectory(directory);
        File.WriteAllText(Path.Combine(AvdHome, profile.Device + ".ini"),
            "avd.ini.encoding=UTF-8\npath=" + directory + "\npath.rel=avd/" + profile.Device +
            ".avd\ntarget=" + profile.Target + "\n");
        var config = Path.Combine(directory, "config.ini");
        if (File.Exists(config)) return;
        File.WriteAllLines(config, new[]
        {
            "AvdId=" + profile.Device, "avd.ini.displayname=" + profile.Name,
            "avd.ini.encoding=UTF-8", "abi.type=x86_64", "hw.cpu.arch=x86_64",
            "tag.id=" + profile.Tag, "tag.display=" + (profile.Store == AndroidStore.GooglePlay ? "Google Play" : "Default"),
            "image.sysdir.1=" + profile.Image,
            "PlayStore.enabled=" + (profile.Store == AndroidStore.GooglePlay ? "true" : "false"),
            "hw.ramSize=" + profile.DefaultRam, "hw.cpu.ncore=4", "hw.lcd.width=540", "hw.lcd.height=960",
            "hw.lcd.density=240", "hw.keyboard=yes", "hw.gpu.enabled=yes", "hw.gpu.mode=software",
            "hw.camera.back=none", "hw.camera.front=none", "disk.dataPartition.size=6G"
        });
    }

    private static string DeviceCommand(string arguments, int timeout = 15000, bool check = true)
    {
        return Run(Adb, "-s " + Serial + " " + arguments, timeout, check);
    }

    private static AndroidProfile ConnectedProfile()
    {
        string[] lines = DeviceCommand("emu avd name", check: false).Split('\n');
        return AndroidProfile.Available.FirstOrDefault(profile => lines.Any(line => line.Trim() == profile.Device));
    }

    public static IntPtr FindWindow(AndroidProfile requested = null)
    {
        IntPtr window = IntPtr.Zero;
        foreach (var process in Process.GetProcessesByName("qemu-system-x86_64"))
        {
            using (process)
            {
                string title = process.MainWindowTitle;
                if (AndroidProfile.Available.Any(profile => (requested == null || requested == profile) &&
                    title == "Android Emulator - " + profile.Device + ":" + Port))
                    window = process.MainWindowHandle;
            }
        }
        return window;
    }

    public static AndroidProfile RunningProfile()
    {
        return AndroidProfile.Available.FirstOrDefault(profile => FindWindow(profile) != IntPtr.Zero);
    }

    private static bool PortAvailable(int port)
    {
        var listener = new TcpListener(IPAddress.Loopback, port);
        try { listener.Start(); return true; }
        catch (SocketException) { return false; }
        finally { listener.Stop(); }
    }

    private static Process StartEmulator(AndroidProfile profile)
    {
        if (!PortAvailable(Port) || !PortAvailable(Port + 1))
            throw new InvalidOperationException("Emülatörün bağlantı noktası kullanımda. Çakışan emülatörü kapatıp tekrar dene.");
        string acceleration = Run(Emulator, "-accel-check", check: false);
        bool accelerated = Regex.IsMatch(acceleration, @"(?m)^0\s*$");
        DeviceSettings settings = DeviceSettings.Load(Root, profile);
        string arguments = "-avd " + profile.Device + " -port " + Port +
            " -memory " + settings.RamMiB + " -gpu software -no-snapshot -accel " + (accelerated ? "auto" : "off");
        if (settings.CardGiB > 0)
            arguments += " -sdcard \"" + PrepareCard(profile, settings.CardGiB) + "\"";
        var info = Tool(Emulator, arguments);
        File.WriteAllText(Log, acceleration + Environment.NewLine);
        var process = new Process { StartInfo = info };
        var logLock = new object();
        DataReceivedEventHandler logLine = (sender, args) =>
        {
            if (args.Data == null) return;
            lock (logLock) File.AppendAllText(Log, args.Data + Environment.NewLine);
        };
        process.OutputDataReceived += logLine;
        process.ErrorDataReceived += logLine;
        process.Start();
        process.BeginOutputReadLine();
        process.BeginErrorReadLine();
        return process;
    }

    private static string PrepareCard(AndroidProfile profile, int size)
    {
        var card = Path.Combine(Root, profile.CardPrefix + size + "g.img");
        if (File.Exists(card)) return card;
        string temporary = card + "." + Guid.NewGuid().ToString("N") + ".tmp";
        try
        {
            Run(Path.Combine(Root, "emulator", "mksdcard.exe"),
                "-l APKDOSYALAR " + size + "G \"" + temporary + "\"", 120000);
            File.Move(temporary, card);
        }
        finally
        {
            if (File.Exists(temporary)) File.Delete(temporary);
        }
        return card;
    }

    public static DeviceSettings ReadSettings(AndroidProfile profile) { return DeviceSettings.Load(Root, profile); }
    public static void SaveSettings(AndroidProfile profile, DeviceSettings settings) { settings.Save(Root, profile); }

    private static void StopDevice(AndroidProfile profile)
    {
        if (ConnectedProfile() != profile)
            throw new InvalidOperationException("Kapatılacak Android cihazı doğrulanamadı.");
        DeviceCommand("emu kill", check: false);
        var deadline = Stopwatch.StartNew();
        while (!PortAvailable(Port) || !PortAvailable(Port + 1) || FindWindow(profile) != IntPtr.Zero)
        {
            if (deadline.Elapsed > TimeSpan.FromSeconds(30))
                throw new TimeoutException("Android kapanmadı. Emülatör penceresini kapatıp tekrar dene.");
            Thread.Sleep(300);
        }
    }

    public static void ResetDevice(AndroidProfile profile)
    {
        EnsureDevice(profile);
        Run(Adb, "start-server");
        AndroidProfile active = ConnectedProfile();
        if (active == profile) StopDevice(profile);
        else if (active == null && (!PortAvailable(Port) || !PortAvailable(Port + 1) || FindWindow(profile) != IntPtr.Zero))
            throw new InvalidOperationException("Sıfırlanacak cihazın kapalı olduğu doğrulanamadı.");
        AndroidReset.DeleteDeviceData(Root, profile);
    }

    private static void StartDevice(AndroidProfile profile, Action<string> progress)
    {
        EnsureDevice(profile);
        progress(profile.Name + " başlatılıyor…");
        Run(Adb, "start-server");
        AndroidProfile active = ConnectedProfile();
        if (active != null && active != profile)
        {
            progress(active.VersionName + " kapatılıyor…");
            StopDevice(active);
        }
        Process emulator = active == profile ? null : StartEmulator(profile);
        var deadline = Stopwatch.StartNew();
        while (true)
        {
            if (ConnectedProfile() == profile && DeviceCommand("shell getprop sys.boot_completed", check: false).Trim() == "1"
                && DeviceCommand("shell pm path android", check: false).StartsWith("package:", StringComparison.Ordinal))
                break;
            if (emulator != null && emulator.HasExited)
            {
                emulator.WaitForExit();
                emulator.Dispose();
                var lastLines = File.ReadLines(Log).Reverse().Take(9).Reverse();
                throw new InvalidOperationException("Emülatör kapanarak başlatmayı durdurdu.\n\n" + string.Join("\n", lastLines));
            }
            if (deadline.Elapsed > TimeSpan.FromMinutes(6))
                throw new TimeoutException("Android açılışı tamamlanamadı. Günlük dosyası:\n" + Log);
            Thread.Sleep(1500);
        }
        if (emulator != null)
        {
            emulator.Exited += (sender, args) => emulator.Dispose();
            emulator.EnableRaisingEvents = true;
        }
        // Ensure the device is usable before the caller sends install and launch commands.
    }

    private static void Install(string apk)
    {
        string install = DeviceCommand("install -r \"" + ShortPath(apk) + "\"", 180000);
        if (!install.Split('\n').Any(line => line.Trim() == "Success"))
            throw new InvalidOperationException("Yükleme tamamlanamadı.\n" + install);
    }

    private static void InstallFromSelection(string apk, bool launchApp, Action<string> progress)
    {
        if (!File.Exists(apk) || !string.Equals(Path.GetExtension(apk), ".apk", StringComparison.OrdinalIgnoreCase))
            throw new InvalidOperationException("Geçerli bir .apk dosyası seç.");
        progress(Path.GetFileName(apk) + " yükleniyor…");
        Install(apk);
        if (!launchApp) return;

        string badging = Run(Aapt, "dump badging \"" + ShortPath(apk) + "\"");
        var package = Regex.Match(badging, @"(?m)^package: name='([A-Za-z0-9_.]+)'");
        if (!package.Success) throw new InvalidOperationException("APK kuruldu ancak paket adı okunamadı.");
        string packageName = package.Groups[1].Value;
        var activity = Regex.Match(badging, @"(?m)^launchable-activity: name='([A-Za-z0-9_.$]+)'");
        if (!activity.Success) return;

        progress("Uygulama açılıyor…");
        string started = DeviceCommand("shell am start -W -a android.intent.action.MAIN -c android.intent.category.LAUNCHER -n " +
            "'" + packageName + "/" + activity.Groups[1].Value + "'", 45000);
        if (!Regex.IsMatch(started, @"(?m)^Status: ok\s*$"))
            throw new InvalidOperationException("APK yüklendi ancak açılamadı.\n" + started);
    }

    public static string[] Open(AndroidProfile profile, string[] apks, bool launchApps, Action<string> progress, Action ready)
    {
        StartDevice(profile, progress);
        if (profile.Store == AndroidStore.GooglePlay) PrepareGooglePlay(profile, progress);
        if (!launchApps) DeviceCommand("shell input keyevent KEYCODE_HOME");
        ready();
        var failures = new List<string>();
        try
        {
            // Compare the bundled version so later Windows releases can update the guest tools.
            string data = Run(Aapt, "dump badging \"" + ShortPath(ToolsApk) + "\"");
            var version = Regex.Match(data, @"(?m)^package:.*?versionCode='(\d+)'");
            string installed = DeviceCommand("shell dumpsys package " + ToolsPackage);
            if (!version.Success || !Regex.IsMatch(installed, @"\bversionCode=" + version.Groups[1].Value + @"\b"))
            {
                progress("Android araçları yükleniyor…");
                Install(ToolsApk);
            }
        }
        catch (Exception error)
        {
            failures.Add("Android araçları: " + error.Message);
        }
        try
        {
            PrepareStore(profile, progress);
        }
        catch (Exception error)
        {
            failures.Add("Mağaza: " + error.Message);
        }
        foreach (string apk in apks)
        {
            try { InstallFromSelection(apk, launchApps, progress); }
            catch (Exception error) { failures.Add(Path.GetFileName(apk) + ": " + error.Message); }
        }
        return failures.ToArray();
    }

    private static void PrepareStore(AndroidProfile profile, Action<string> progress)
    {
        const string package = "org.fdroid.fdroid";
        if (profile.Store == AndroidStore.FDroid)
        {
            if (!DeviceCommand("shell pm path " + package, check: false).StartsWith("package:", StringComparison.Ordinal))
            {
                progress("F-Droid kuruluyor…");
                Install(FDroidApk);
            }
            return;
        }
        if (profile != AndroidProfile.Android15) return;
        string marker = Path.Combine(Root, "legacy-store-removed");
        if (File.Exists(marker)) return;
        if (DeviceCommand("shell pm path " + package, check: false).StartsWith("package:", StringComparison.Ordinal))
        {
            string result = DeviceCommand("uninstall " + package, 30000);
            if (result.Trim() != "Success") throw new InvalidOperationException(result);
        }
        File.WriteAllText(marker, "");
    }

    private static readonly string[] ExtraGoogleApps =
    {
        "com.android.chrome", "com.google.android.googlequicksearchbox", "com.google.android.gm",
        "com.google.android.apps.maps", "com.google.android.youtube", "com.google.android.apps.photos",
        "com.google.android.apps.docs", "com.google.android.apps.docs.editors.docs",
        "com.google.android.apps.docs.editors.sheets", "com.google.android.apps.docs.editors.slides",
        "com.google.android.apps.tachyon", "com.google.android.apps.meetings", "com.google.android.videos",
        "com.google.android.apps.youtube.music", "com.google.android.music", "com.google.android.play.games",
        "com.google.android.apps.books", "com.google.android.apps.magazines", "com.google.android.apps.podcasts",
        "com.google.android.keep", "com.google.android.apps.googleassistant", "com.google.android.apps.bard",
        "com.google.android.apps.subscriptions.red", "com.google.android.apps.chromecast.app",
        "com.google.android.apps.walletnfcrel", "com.google.android.apps.adm", "com.google.android.apps.nbu.files",
        "com.google.android.apps.recorder", "com.google.android.apps.translate", "com.google.android.calendar",
        "com.google.android.contacts", "com.google.android.apps.messaging", "com.google.android.deskclock",
        "com.google.android.dialer", "com.google.android.calculator"
    };

    private static void PrepareGooglePlay(AndroidProfile profile, Action<string> progress)
    {
        string marker = Path.Combine(AvdHome, profile.Device + ".avd", "play-apps-prepared-v2");
        if (File.Exists(marker)) return;
        progress("Google Play hazırlanıyor…");
        string packages = DeviceCommand("shell pm list packages -s --user 0");
        var systemApps = new HashSet<string>(packages.Split('\n').Select(line => line.Trim())
            .Where(line => line.StartsWith("package:", StringComparison.Ordinal))
            .Select(line => line.Substring("package:".Length)), StringComparer.Ordinal);
        if (!systemApps.Contains("com.android.vending") || !systemApps.Contains("com.google.android.gms"))
            throw new InvalidOperationException("Google Play Store ve gerekli hizmetleri sistem imajında bulunamadı.");

        foreach (string package in ExtraGoogleApps.Where(systemApps.Contains))
        {
            string removed = DeviceCommand("shell pm uninstall -k --user 0 " + package, check: false);
            if (removed.Split('\n').Any(line => line.Trim() == "Success")) continue;
            string disabled = DeviceCommand("shell pm disable-user --user 0 " + package, check: false);
            if (!disabled.EndsWith("new state: disabled-user", StringComparison.Ordinal))
                throw new InvalidOperationException("Ek Google uygulaması kaldırılamadı: " + package + "\n" + removed);
        }
        File.WriteAllText(marker, "");
    }

    public static void CopyToDownloads(AndroidProfile profile, string[] apks)
    {
        if (ConnectedProfile() != profile) throw new InvalidOperationException("Önce Android’i başlat.");
        DeviceCommand("shell mkdir -p /sdcard/Download");
        foreach (string apk in apks)
        {
            string name = Regex.Replace(Path.GetFileNameWithoutExtension(apk), @"[^\p{L}\p{Nd} _-]", "_");
            if (string.IsNullOrWhiteSpace(name)) name = "Uygulama";
            string target = "/sdcard/Download/" + name + ".apk";
            int suffix = 2;
            while (DeviceCommand("shell \"test -e '" + target + "' && echo exists\"", check: false) == "exists")
                target = "/sdcard/Download/" + name + "-" + suffix++ + ".apk";
            DeviceCommand("push \"" + ShortPath(apk) + "\" \"" + target + "\"", 180000);
        }
    }

}
