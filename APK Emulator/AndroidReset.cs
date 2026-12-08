using System;
using System.Collections.Generic;
using System.Drawing;
using System.IO;
using System.Windows.Forms;

internal static class AndroidReset
{
    private const string Marker = ".android-reset";

    public static void DeleteDeviceData(string root, AndroidProfile profile)
    {
        root = Path.GetFullPath(root);
        string avdHome = Path.Combine(root, "avd");
        string avdName = profile.Device + ".avd";
        string avd = Path.Combine(avdHome, avdName);
        string staging = Path.Combine(root, "android-reset-" + profile.Device);

        RejectLink(root);
        RejectLink(avdHome);
        ValidateTree(avd);
        DeleteStaging(staging);

        var cards = new List<string>();
        foreach (int size in DeviceSettings.CardChoices)
        {
            if (size == 0) continue;
            string card = profile.CardPrefix + size + "g.img";
            foreach (string name in new[] { card, card + ".qcow2" })
            {
                string path = Path.Combine(root, name);
                RejectLink(path);
                if (File.Exists(path)) cards.Add(name);
            }
        }

        Directory.CreateDirectory(staging);
        File.WriteAllText(Path.Combine(staging, Marker), profile.Device);
        bool movedDevice = false;
        var movedCards = new List<string>();
        try
        {
            if (Directory.Exists(avd))
            {
                Directory.Move(avd, Path.Combine(staging, avdName));
                movedDevice = true;
            }
            foreach (string name in cards)
            {
                File.Move(Path.Combine(root, name), Path.Combine(staging, name));
                movedCards.Add(name);
            }
        }
        catch (Exception error)
        {
            foreach (string name in movedCards) File.Move(Path.Combine(staging, name), Path.Combine(root, name));
            if (movedDevice) Directory.Move(Path.Combine(staging, avdName), avd);
            throw new IOException("Sanal cihazın dosyaları sıfırlamaya hazırlanamadı.", error);
        }
        DeleteStaging(staging);
    }

    private static void DeleteStaging(string path)
    {
        if (!Directory.Exists(path)) return;
        ValidateTree(path);
        if (!File.Exists(Path.Combine(path, Marker)))
            throw new IOException("Sıfırlama klasörü doğrulanamadı: " + path);
        try { Directory.Delete(path, true); }
        catch (IOException error)
        {
            throw new IOException("Eski Android dosyalarının tamamı silinemedi. Klasör: " + path, error);
        }
    }

    private static void ValidateTree(string path)
    {
        RejectLink(path);
        if (!Directory.Exists(path)) return;
        var directories = new Stack<string>();
        directories.Push(path);
        while (directories.Count > 0)
        {
            string directory = directories.Pop();
            RejectLink(directory);
            foreach (string entry in Directory.EnumerateFileSystemEntries(directory))
            {
                RejectLink(entry);
                if (Directory.Exists(entry)) directories.Push(entry);
            }
        }
    }

    private static void RejectLink(string path)
    {
        FileAttributes attributes;
        try { attributes = File.GetAttributes(path); }
        catch (FileNotFoundException) { return; }
        catch (DirectoryNotFoundException) { return; }
        if ((attributes & FileAttributes.ReparsePoint) != 0)
            throw new IOException("Sıfırlama durduruldu. Beklenmeyen dosya bağlantısı: " + path);
    }
}

internal sealed class ResetDialog : Form
{
    private const string Confirmation = "evet onaylıyorum";

    public ResetDialog(AndroidProfile profile)
    {
        Text = "Android’i sıfırla";
        StartPosition = FormStartPosition.CenterParent;
        ShowInTaskbar = false;
        FormBorderStyle = FormBorderStyle.FixedDialog;
        MinimizeBox = MaximizeBox = false;
        AutoScaleMode = AutoScaleMode.Dpi;
        ClientSize = new Size(490, 287);
        BackColor = Launcher.Background;
        ForeColor = Color.White;
        Font = new Font("Segoe UI", 10);

        Controls.Add(new Label { Text = "Android’in tüm verileri silinecek", Location = new Point(20, 16),
            AutoSize = true, Font = new Font("Segoe UI", 17, FontStyle.Bold) });
        Controls.Add(new Label
        {
            Location = new Point(22, 57), Size = new Size(446, 90),
            Text = profile.Name + " cihazındaki tüm uygulamalar, hesaplar, ayarlar ve dosyalar, SD kart verileri dahil, kalıcı olarak silinecek. " +
                "Android, başlatıcının yerleşik uygulamalarıyla temiz kurulumdan açılacak."
        });
        Controls.Add(new Label { Text = "Onaylamak için evet onaylıyorum yazıp Enter’a bas.",
            Location = new Point(22, 149), AutoSize = true, ForeColor = Launcher.Muted });
        var input = new TextBox { AccessibleName = "Yazılı sıfırlama onayı",
            Location = new Point(22, 177), Width = 446, MaxLength = 40 };
        var status = new Label { Location = new Point(22, 219), Size = new Size(305, 45),
            ForeColor = Color.LightSalmon };
        input.TextChanged += (sender, args) => status.Text = "";
        input.PreviewKeyDown += (sender, args) =>
        {
            if (args.KeyCode == Keys.Enter) args.IsInputKey = true;
        };
        input.KeyDown += (sender, args) =>
        {
            if (args.KeyCode != Keys.Enter) return;
            args.SuppressKeyPress = true;
            if (string.Equals(input.Text, Confirmation, StringComparison.Ordinal))
                DialogResult = DialogResult.OK;
            else
                status.Text = "Onay ifadesini yukarıdaki gibi yaz.";
        };
        Controls.Add(input);
        Controls.Add(status);
        var cancel = Launcher.MakeButton("Vazgeç", new Point(350, 221), new Size(118, 37), false);
        cancel.DialogResult = DialogResult.Cancel;
        Controls.Add(cancel);
        CancelButton = cancel;
        ActiveControl = input;
    }
}
