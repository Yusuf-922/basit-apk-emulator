using System;
using System.Drawing;
using System.Runtime.InteropServices;
using System.Text;
using System.Windows.Forms;

internal sealed class EmulatorPanel : Form
{
    private const uint OwnerWindow = 4;
    private readonly IntPtr emulator;
    private readonly ToolTip tips = new ToolTip();
    private readonly ContextMenuStrip apkMenu = new ContextMenuStrip();

    public EmulatorPanel(IntPtr emulator, Action toggle, Action install, Action copy)
    {
        this.emulator = emulator;
        FormBorderStyle = FormBorderStyle.None;
        StartPosition = FormStartPosition.Manual;
        ShowInTaskbar = false;
        ClientSize = new Size(50, 88);
        BackColor = Launcher.Background;
        Text = "Emülatör yan paneli";

        Add("⛶", "Tam ekran", 4, button => toggle());
        Add("+", "APK ekle", 46, button => apkMenu.Show(button, new Point(0, button.Height)));
        apkMenu.Items.Add("Windows’tan APK yükle ve aç", null, (sender, args) => install());
        apkMenu.Items.Add("APK dosyalarını Android’e kopyala", null, (sender, args) => copy());
    }

    protected override CreateParams CreateParams
    {
        get
        {
            var parameters = base.CreateParams;
            parameters.Parent = emulator;
            parameters.ExStyle |= 0x80; // WS_EX_TOOLWINDOW
            return parameters;
        }
    }

    protected override bool ShowWithoutActivation { get { return true; } }

    private void Add(string icon, string name, int y, Action<Button> action)
    {
        var button = Launcher.MakeButton(icon, new Point(4, y), new Size(42, 38), false);
        button.AccessibleName = name;
        button.Font = new Font("Segoe UI Symbol", 13);
        tips.SetToolTip(button, name);
        button.Click += (sender, args) => action(button);
        Controls.Add(button);
    }

    public void Follow(bool fullscreen)
    {
        NativeRect display;
        if (fullscreen || IsIconic(emulator) || !IsWindowVisible(emulator) || !GetWindowRect(emulator, out display))
        {
            if (Visible) Hide();
            return;
        }

        uint process;
        uint thread = GetWindowThreadProcessId(emulator, out process);
        Rectangle rail = Rectangle.Empty;
        EnumThreadWindows(thread, (window, unused) =>
        {
            NativeRect rect;
            if (GetWindow(window, OwnerWindow) != emulator || !IsWindowVisible(window) ||
                !GetWindowRect(window, out rect) || rect.Height < 180 || rect.Width > 130) return true;
            var title = new StringBuilder(32);
            GetWindowText(window, title, title.Capacity);
            if (title.ToString() == "Emulator") rail = rect.Rectangle;
            return true;
        }, IntPtr.Zero);

        Rectangle screen = Screen.FromHandle(emulator).WorkingArea;
        int x = display.Right + 3, y = display.Top + 32;
        if (!rail.IsEmpty)
        {
            x = rail.Left + (rail.Width - Width) / 2;
            y = rail.Bottom + 4;
            if (y + Height > screen.Bottom)
            {
                x = rail.Right + 4;
                y = rail.Top;
            }
            if (x + Width > screen.Right) x = display.Left - Width - 4;
        }
        x = Math.Max(screen.Left, Math.Min(x, screen.Right - Width));
        y = Math.Max(screen.Top, Math.Min(y, screen.Bottom - Height));
        if (Left != x || Top != y) Location = new Point(x, y);
        if (!Visible) Show();
        if (GetWindow(Handle, OwnerWindow) != emulator)
        {
            if (IntPtr.Size == 8) SetWindowLongPtr(Handle, -8, emulator);
            else SetWindowLong(Handle, -8, emulator.ToInt32());
        }
    }

    protected override void Dispose(bool disposing)
    {
        if (disposing)
        {
            tips.Dispose();
            apkMenu.Dispose();
        }
        base.Dispose(disposing);
    }

    [StructLayout(LayoutKind.Sequential)]
    private struct NativeRect
    {
        public int Left, Top, Right, Bottom;
        public int Width { get { return Right - Left; } }
        public int Height { get { return Bottom - Top; } }
        public Rectangle Rectangle { get { return Rectangle.FromLTRB(Left, Top, Right, Bottom); } }
    }

    private delegate bool EnumWindow(IntPtr window, IntPtr parameter);
    [DllImport("user32.dll")] private static extern bool GetWindowRect(IntPtr window, out NativeRect rect);
    [DllImport("user32.dll")] private static extern bool IsIconic(IntPtr window);
    [DllImport("user32.dll")] private static extern bool IsWindowVisible(IntPtr window);
    [DllImport("user32.dll")] private static extern IntPtr GetWindow(IntPtr window, uint command);
    [DllImport("user32.dll")] private static extern uint GetWindowThreadProcessId(IntPtr window, out uint process);
    [DllImport("user32.dll")] private static extern bool EnumThreadWindows(uint thread, EnumWindow callback, IntPtr parameter);
    [DllImport("user32.dll", EntryPoint = "SetWindowLongPtrW")]
    private static extern IntPtr SetWindowLongPtr(IntPtr window, int index, IntPtr value);
    [DllImport("user32.dll", EntryPoint = "SetWindowLongW")]
    private static extern int SetWindowLong(IntPtr window, int index, int value);
    [DllImport("user32.dll", CharSet = CharSet.Unicode)]
    private static extern int GetWindowText(IntPtr window, StringBuilder title, int length);
}
