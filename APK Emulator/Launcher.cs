using System;
using System.Collections.Generic;
using System.Drawing;
using System.IO;
using System.Linq;
using System.Runtime.InteropServices;
using System.Threading;
using System.Threading.Tasks;
using System.Windows.Forms;

internal sealed class Launcher : Form
{
    private const string LauncherTitle = "APK Emülatörü";
    private static readonly uint ShowLauncherMessage = RegisterWindowMessage("BasitApkEmulator.ShowLauncher");
    internal static readonly Color Background = Color.FromArgb(20, 27, 43);
    internal static readonly Color Muted = Color.FromArgb(175, 191, 216);
    private static readonly Color PanelColor = Color.FromArgb(31, 42, 63);
    private static readonly Color Accent = Color.FromArgb(150, 221, 252);
    private readonly ListBox selection = new ListBox();
    private readonly ComboBox version = new ComboBox();
    private readonly Label status = new Label();
    private readonly Label versionLabel = new Label();
    private readonly Label apksLabel = new Label();
    private readonly Label ramPreview = new Label();
    private readonly Panel storePanel = new Panel();
    private readonly Label storeTitle = new Label();
    private readonly RadioButton emptyStore = new RadioButton();
    private readonly RadioButton fdroidStore = new RadioButton();
    private readonly RadioButton playStore = new RadioButton();
    private readonly List<string> pending = new List<string>();
    private readonly Button start, choose, clear, storeBack;
    private readonly NotifyIcon tray;
    private readonly ContextMenuStrip trayMenu = new ContextMenuStrip();
    private readonly ContextMenuStrip settingsMenu = new ContextMenuStrip();
    private readonly System.Windows.Forms.Timer panelTimer = new System.Windows.Forms.Timer { Interval = 300 };
    private EmulatorPanel panel;
    private IntPtr panelOwner;
    private FullscreenWindow fullscreen;
    private bool working, exiting, showingStores;

    internal static Button MakeButton(string text, Point position, Size size, bool primary)
    {
        var button = new Button
        {
            Text = text, Location = position, Size = size, FlatStyle = FlatStyle.Flat,
            BackColor = primary ? Accent : PanelColor, ForeColor = primary ? Background : Color.White,
            Font = new Font("Segoe UI", 10, FontStyle.Bold), Cursor = Cursors.Hand, UseVisualStyleBackColor = false
        };
        button.FlatAppearance.BorderSize = 0;
        return button;
    }

    public Launcher(string[] initial)
    {
        Text = LauncherTitle;
        StartPosition = FormStartPosition.CenterScreen;
        ClientSize = new Size(560, 395);
        AutoScaleMode = AutoScaleMode.Dpi;
        FormBorderStyle = FormBorderStyle.FixedSingle;
        MaximizeBox = false;
        BackColor = Background;
        ForeColor = Color.White;
        Font = new Font("Segoe UI", 11);
        AllowDrop = true;

        Controls.Add(new Label { Text = Text, Location = new Point(25, 21), AutoSize = true,
            Font = new Font("Segoe UI", 25, FontStyle.Bold) });
        var settings = MakeButton("⋯", new Point(487, 24), new Size(44, 36), false);
        settings.AccessibleName = "Ayarlar";
        settings.Font = new Font("Segoe UI Symbol", 13);
        settings.Click += (sender, args) => settingsMenu.Show(settings, new Point(0, settings.Height));
        settingsMenu.Items.Add("Bellek ve depolama", null, (sender, args) =>
        {
            using (var dialog = new SettingsWindow(SelectedProfile)) dialog.ShowDialog(this);
        });
        settingsMenu.Items.Add("Android’i sıfırla…", null, async (sender, args) => await ResetAndroid());
        Controls.Add(settings);

        versionLabel.Text = "Android sürümü";
        versionLabel.AutoSize = true;
        versionLabel.ForeColor = Muted;
        versionLabel.Location = new Point(29, 81);
        Controls.Add(versionLabel);
        version.AccessibleName = "Android sürümü";
        version.Location = new Point(165, 77);
        version.Width = 366;
        version.DropDownStyle = ComboBoxStyle.DropDownList;
        version.Items.Add("Varsayılan · Android 15");
        version.Items.AddRange(AndroidProfile.Versions);
        version.SelectedIndex = 0;
        Controls.Add(version);
        apksLabel.Text = "Başlangıç APK’ları isteğe bağlı";
        apksLabel.AutoSize = true;
        apksLabel.ForeColor = Muted;
        apksLabel.Location = new Point(29, 122);
        Controls.Add(apksLabel);
        ramPreview.ForeColor = Muted;
        ramPreview.TextAlign = ContentAlignment.MiddleRight;
        ramPreview.Location = new Point(335, 118);
        ramPreview.Size = new Size(196, 27);
        Controls.Add(ramPreview);

        selection.Location = new Point(29, 150);
        selection.Size = new Size(502, 92);
        selection.IntegralHeight = false;
        selection.BackColor = PanelColor;
        selection.ForeColor = Color.White;
        selection.BorderStyle = BorderStyle.None;
        selection.HorizontalScrollbar = true;
        selection.AccessibleName = "Başlangıç APK’ları";
        selection.AllowDrop = true;
        Controls.Add(selection);

        choose = MakeButton("APK ekle", new Point(29, 254), new Size(112, 36), false);
        choose.Click += (sender, args) => AddFiles(PickApks(this));
        Controls.Add(choose);
        clear = MakeButton("Listeyi temizle", new Point(150, 254), new Size(130, 36), false);
        clear.Click += (sender, args) => { pending.Clear(); RefreshList(); };
        Controls.Add(clear);
        storePanel.Location = new Point(29, 77);
        storePanel.Size = new Size(502, 225);
        storePanel.BackColor = PanelColor;
        storePanel.Visible = false;
        storeTitle.Location = new Point(16, 12);
        storeTitle.Size = new Size(470, 32);
        storeTitle.Font = new Font("Segoe UI", 15, FontStyle.Bold);
        storePanel.Controls.Add(storeTitle);
        emptyStore.Text = "Boş";
        emptyStore.Location = new Point(19, 52);
        emptyStore.AutoSize = true;
        emptyStore.Checked = true;
        storePanel.Controls.Add(emptyStore);
        fdroidStore.Text = "F-Droid";
        fdroidStore.Location = new Point(19, 85);
        fdroidStore.AutoSize = true;
        storePanel.Controls.Add(fdroidStore);
        playStore.Text = "Google Play";
        playStore.Location = new Point(19, 118);
        playStore.AutoSize = true;
        storePanel.Controls.Add(playStore);
        storePanel.Controls.Add(new Label { Text = "Play Store ve gereken Google sistem bileşenleri kurulur.",
            Location = new Point(38, 152), Size = new Size(444, 62), ForeColor = Muted });
        Controls.Add(storePanel);
        storeBack = MakeButton("Geri", new Point(29, 315), new Size(96, 46), false);
        storeBack.Click += (sender, args) => SetStoreStage(false);
        storeBack.Visible = false;
        Controls.Add(storeBack);
        start = MakeButton("Android’i başlat", new Point(343, 315), new Size(188, 46), true);
        start.Click += async (sender, args) =>
        {
            if (version.SelectedIndex > 0 && !showingStores)
            {
                SetStoreStage(true);
                return;
            }
            if (await Launch(SelectedProfile, pending.ToArray(), launchApps: false))
            {
                pending.Clear();
                version.SelectedIndex = 0;
                SetStoreStage(false);
            }
        };
        Controls.Add(start);
        AcceptButton = start;

        status.Location = new Point(29, 314);
        status.Size = new Size(300, 62);
        status.ForeColor = Muted;
        Controls.Add(status);
        DragEnter += OnDrag;
        selection.DragEnter += OnDrag;
        DragDrop += OnDrop;
        selection.DragDrop += OnDrop;

        trayMenu.Items.Add("Başlatıcıyı göster", null, (sender, args) => RestoreLauncher());
        trayMenu.Items.Add("APK ekle", null, (sender, args) => PickWhileRunning(this, copy: false));
        trayMenu.Items.Add("Başlatıcıdan çık", null, (sender, args) => { exiting = true; Close(); });
        tray = new NotifyIcon { Icon = SystemIcons.Application, Text = Text, ContextMenuStrip = trayMenu };
        tray.DoubleClick += (sender, args) => RestoreLauncher();
        version.SelectedIndexChanged += (sender, args) => RefreshList();
        version.SelectionChangeCommitted += (sender, args) =>
        {
            if (version.SelectedIndex > 0) SetStoreStage(true);
        };
        panelTimer.Tick += (sender, args) => SyncPanel();
        panelTimer.Start();
        AddFiles(initial);
    }

    private void RestoreLauncher()
    {
        Show();
        WindowState = FormWindowState.Normal;
        Activate();
    }

    private AndroidProfile SelectedVersion
    {
        get { return version.SelectedItem as AndroidProfile ?? AndroidProfile.Android15; }
    }

    private AndroidProfile SelectedProfile
    {
        get
        {
            if (!showingStores || emptyStore.Checked) return SelectedVersion;
            return SelectedVersion.WithStore(playStore.Checked ? AndroidStore.GooglePlay : AndroidStore.FDroid);
        }
    }

    private void SetStoreStage(bool show)
    {
        showingStores = show;
        storePanel.Visible = storeBack.Visible = show;
        versionLabel.Visible = version.Visible = ramPreview.Visible = apksLabel.Visible =
            selection.Visible = choose.Visible = clear.Visible = !show;
        if (show)
        {
            storeTitle.Text = SelectedVersion.VersionName + " için mağaza seç";
            emptyStore.Checked = true;
            emptyStore.Focus();
        }
        status.Location = new Point(show ? 138 : 29, 314);
        status.Width = show ? 197 : 300;
        RefreshList();
    }

    private static string[] PickApks(IWin32Window owner)
    {
        using (var chooser = new OpenFileDialog
        {
            Title = "Bir veya birkaç APK seç",
            Filter = "Android uygulaması (*.apk)|*.apk",
            Multiselect = true, CheckFileExists = true, RestoreDirectory = true
        })
            return chooser.ShowDialog(owner) == DialogResult.OK ? chooser.FileNames : new string[0];
    }

    private static bool IsApk(string path)
    {
        return File.Exists(path) && string.Equals(Path.GetExtension(path), ".apk", StringComparison.OrdinalIgnoreCase);
    }

    private void AddFiles(IEnumerable<string> files)
    {
        foreach (string file in files.Where(IsApk).Select(Path.GetFullPath))
            if (!pending.Contains(file, StringComparer.OrdinalIgnoreCase)) pending.Add(file);
        RefreshList();
    }

    private void RefreshList()
    {
        selection.Items.Clear();
        if (pending.Count == 0) selection.Items.Add("APK dosyalarını buraya da bırakabilirsin.");
        else selection.Items.AddRange(pending.Select(Path.GetFileName).ToArray());
        clear.Enabled = !working && pending.Count > 0;
        start.Text = !showingStores && version.SelectedIndex > 0
            ? "Mağaza seç" : (pending.Count == 0 ? "Android’i başlat" : "Başlat ve APK’ları kur");
        status.Text = pending.Count == 0 ? "Android ana ekranı açılır." : pending.Count + " APK seçildi.";
        double ram = SelectedVersion.DefaultRam / 1024.0;
        ramPreview.Text = "Varsayılan RAM: " + ram.ToString("0.#",
            System.Globalization.CultureInfo.GetCultureInfo("tr-TR")) + " GB";
    }

    private void OnDrag(object sender, DragEventArgs e)
    {
        var files = e.Data.GetData(DataFormats.FileDrop) as string[];
        e.Effect = !working && !showingStores && files != null && files.Any(IsApk)
            ? DragDropEffects.Copy : DragDropEffects.None;
    }

    private void OnDrop(object sender, DragEventArgs e)
    {
        OnDrag(sender, e);
        if (e.Effect == DragDropEffects.Copy) AddFiles((string[])e.Data.GetData(DataFormats.FileDrop));
    }

    private void SyncPanel()
    {
        IntPtr window = Android.FindWindow();
        if (window != panelOwner || (panel != null && panel.IsDisposed))
        {
            if (panel != null) panel.Dispose();
            panel = null;
            panelOwner = window;
        }
        if (window == IntPtr.Zero) return;
        if (panel == null)
            panel = new EmulatorPanel(window, ToggleFullscreen, () => PickWhileRunning(panel, copy: false),
                () => PickWhileRunning(panel, copy: true));
        panel.Follow(fullscreen != null);
    }

    private void ToggleFullscreen()
    {
        IntPtr window = Android.FindWindow();
        if (window == IntPtr.Zero || fullscreen != null) return;
        fullscreen = new FullscreenWindow(window);
        fullscreen.FormClosed += (sender, args) => { fullscreen = null; if (!exiting) SyncPanel(); };
        SyncPanel();
        fullscreen.Show();
    }

    private void SetWorking(bool state)
    {
        working = state;
        start.Enabled = choose.Enabled = version.Enabled = storeBack.Enabled =
            emptyStore.Enabled = fdroidStore.Enabled = playStore.Enabled = !state;
        clear.Enabled = !state && pending.Count > 0;
    }

    private void ToTray()
    {
        if (IsDisposed || exiting) return;
        tray.Visible = true;
        IntPtr window = Android.FindWindow();
        if (Visible && window != IntPtr.Zero) SetForegroundWindow(window);
        Hide();
        SyncPanel();
    }

    private void Report(string text, string[] failures)
    {
        status.Text = text;
        if (failures.Length == 0) return;
        MessageBox.Show((IWin32Window)panel ?? this, string.Join("\n\n", failures), Text,
            MessageBoxButtons.OK, MessageBoxIcon.Information);
    }

    private async Task ResetAndroid()
    {
        if (working) return;
        AndroidProfile profile = SelectedProfile;
        using (var confirmation = new ResetDialog(profile))
            if (confirmation.ShowDialog(this) != DialogResult.OK) return;
        if (fullscreen != null) fullscreen.Close();
        if (await Launch(profile, new string[0], launchApps: false, reset: true))
        {
            pending.Clear();
            version.SelectedIndex = 0;
            SetStoreStage(false);
        }
    }

    private async Task<bool> Launch(AndroidProfile profile, string[] files, bool launchApps, bool reset = false)
    {
        if (working) return false;
        SetWorking(true);
        var progress = new Progress<string>(message => { if (!IsDisposed) status.Text = message; });
        try
        {
            string[] failures = await Task.Run(() =>
            {
                if (reset)
                {
                    ((IProgress<string>)progress).Report("Android sıfırlanıyor…");
                    Android.ResetDevice(profile);
                }
                return Android.Open(profile, files, launchApps, ((IProgress<string>)progress).Report,
                    () => { if (!IsDisposed) BeginInvoke((Action)ToTray); });
            });
            if (!IsDisposed) Report(failures.Length == 0 ? "Android çalışıyor." : "Bazı işlemler tamamlanamadı.", failures);
            return failures.Length == 0;
        }
        catch (Exception error)
        {
            if (!IsDisposed) Report(reset ? "Sıfırlama tamamlanamadı." : "Android başlatılamadı.", new[] { error.Message });
            return false;
        }
        finally { if (!IsDisposed) SetWorking(false); }
    }

    private async void PickWhileRunning(IWin32Window owner, bool copy)
    {
        if (working) return;
        AndroidProfile profile = Android.RunningProfile();
        if (profile == null)
        {
            RestoreLauncher();
            AddFiles(PickApks(this));
            return;
        }
        string[] files = PickApks(owner);
        if (files.Length == 0) return;
        if (!copy) { await Launch(profile, files, launchApps: true); return; }
        SetWorking(true);
        try
        {
            await Task.Run(() => Android.CopyToDownloads(profile, files));
            if (!IsDisposed)
                MessageBox.Show(owner, "APK’lar Android’in İndirilenler klasöründe. APK Kitaplığı’ndan seçebilirsin.",
                    Text, MessageBoxButtons.OK, MessageBoxIcon.Information);
        }
        catch (Exception error) { if (!IsDisposed) Report("Kopyalama tamamlanamadı.", new[] { error.Message }); }
        finally { if (!IsDisposed) SetWorking(false); }
    }

    protected override void OnFormClosing(FormClosingEventArgs e)
    {
        if (!exiting && e.CloseReason == CloseReason.UserClosing && (working || Android.FindWindow() != IntPtr.Zero))
        {
            e.Cancel = true;
            tray.Visible = true;
            Hide();
            return;
        }
        exiting = true;
        panelTimer.Stop();
        if (fullscreen != null) fullscreen.Close();
        if (panel != null) panel.Dispose();
        tray.Dispose();
        trayMenu.Dispose();
        settingsMenu.Dispose();
        panelTimer.Dispose();
        base.OnFormClosing(e);
    }

    [DllImport("user32.dll")] private static extern bool SetForegroundWindow(IntPtr window);
    [DllImport("user32.dll", CharSet = CharSet.Unicode)]
    private static extern uint RegisterWindowMessage(string name);
    [DllImport("user32.dll", CharSet = CharSet.Unicode)]
    private static extern IntPtr FindWindow(string className, string title);
    [DllImport("user32.dll")]
    private static extern bool PostMessage(IntPtr window, uint message, IntPtr wParam, IntPtr lParam);

    protected override void WndProc(ref Message message)
    {
        if (ShowLauncherMessage != 0 && message.Msg == ShowLauncherMessage) RestoreLauncher();
        else base.WndProc(ref message);
    }

    [STAThread]
    public static void Main(string[] args)
    {
        bool first;
        using (var mutex = new Mutex(true, @"Local\BasitApkEmulator", out first))
        {
            if (!first)
            {
                IntPtr existing = FindWindow(null, LauncherTitle);
                if (existing != IntPtr.Zero && ShowLauncherMessage != 0)
                    PostMessage(existing, ShowLauncherMessage, IntPtr.Zero, IntPtr.Zero);
                return;
            }
            Application.EnableVisualStyles();
            Application.SetCompatibleTextRenderingDefault(false);
            Application.Run(new Launcher(args));
        }
    }
}
