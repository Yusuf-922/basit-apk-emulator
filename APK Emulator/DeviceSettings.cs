using System;
using System.Drawing;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Windows.Forms;

internal sealed class DeviceSettings
{
    public static readonly int[] RamChoices = { 2560, 3072, 4096, 6144, 8192 };
    public static readonly int[] CardChoices = { 0, 1, 2, 4, 8, 16 };
    public int RamMiB = 2560;
    public int CardGiB;

    public static DeviceSettings Load(string root, AndroidProfile profile)
    {
        var settings = new DeviceSettings { RamMiB = profile.DefaultRam };
        string path = Path.Combine(root, profile.SettingsFile);
        if (!File.Exists(path)) return settings;
        var lines = File.ReadAllLines(path);
        int ram, card;
        if (lines.Length > 0 && int.TryParse(lines[0], out ram) && ram >= profile.MinimumRam && RamChoices.Contains(ram))
            settings.RamMiB = ram;
        if (lines.Length > 1 && int.TryParse(lines[1], out card) && CardChoices.Contains(card))
            settings.CardGiB = card;
        return settings;
    }

    public void Save(string root, AndroidProfile profile)
    {
        Directory.CreateDirectory(root);
        string path = Path.Combine(root, profile.SettingsFile);
        string temp = path + ".tmp";
        File.WriteAllLines(temp, new[] { RamMiB.ToString(CultureInfo.InvariantCulture),
            CardGiB.ToString(CultureInfo.InvariantCulture) });
        if (File.Exists(path)) File.Replace(temp, path, null);
        else File.Move(temp, path);
    }
}

internal sealed class SettingsWindow : Form
{
    public SettingsWindow(AndroidProfile profile)
    {
        DeviceSettings settings = Android.ReadSettings(profile);
        Text = profile.VersionName + " ayarları";
        StartPosition = FormStartPosition.CenterParent;
        ShowInTaskbar = false;
        FormBorderStyle = FormBorderStyle.FixedDialog;
        MinimizeBox = MaximizeBox = false;
        AutoScaleMode = AutoScaleMode.Dpi;
        ClientSize = new Size(410, 270);
        BackColor = Launcher.Background;
        ForeColor = Color.White;
        Font = new Font("Segoe UI", 10);
        Controls.Add(new Label { Text = "Bellek ve depolama", Location = new Point(19, 14),
            AutoSize = true, Font = new Font("Segoe UI", 16, FontStyle.Bold) });
        Controls.Add(new Label { Text = "RAM", Location = new Point(22, 65), AutoSize = true });
        Controls.Add(new Label { Text = "Ek SD kart", Location = new Point(22, 103), AutoSize = true });
        var ram = new ComboBox { AccessibleName = "RAM", Location = new Point(149, 62), Width = 235,
            DropDownStyle = ComboBoxStyle.DropDownList };
        int[] ramChoices = DeviceSettings.RamChoices.Where(value => value >= profile.MinimumRam).ToArray();
        foreach (int value in ramChoices)
            ram.Items.Add((value / 1024.0).ToString("0.#", CultureInfo.GetCultureInfo("tr-TR")) + " GB");
        ram.SelectedIndex = Array.IndexOf(ramChoices, settings.RamMiB);
        Controls.Add(ram);
        var storage = new ComboBox { AccessibleName = "Ek SD kart", Location = new Point(149, 100), Width = 235,
            DropDownStyle = ComboBoxStyle.DropDownList };
        foreach (int value in DeviceSettings.CardChoices) storage.Items.Add(value == 0 ? "Kapalı" : value + " GB");
        storage.SelectedIndex = Array.IndexOf(DeviceSettings.CardChoices, settings.CardGiB);
        Controls.Add(storage);
        Controls.Add(new Label
        {
            Location = new Point(22, 139), Size = new Size(362, 75), ForeColor = Launcher.Muted,
            Text = "Android’in dahili depolaması 6 GB. Her boyut ayrı bir SD karttır ve dosyalarını saklar. " +
                "Seçimler emülatörü kapatıp yeniden açtığında uygulanır."
        });
        var save = Launcher.MakeButton("Kaydet", new Point(270, 216), new Size(114, 37), true);
        save.Click += (sender, args) =>
        {
            settings.RamMiB = ramChoices[ram.SelectedIndex];
            settings.CardGiB = DeviceSettings.CardChoices[storage.SelectedIndex];
            try
            {
                Android.SaveSettings(profile, settings);
                DialogResult = DialogResult.OK;
            }
            catch (IOException error)
            {
                MessageBox.Show(this, error.Message, Text, MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        };
        Controls.Add(save);
        AcceptButton = save;
    }

}
