using System;
using System.Collections.Generic;
using System.Drawing;
using System.Runtime.InteropServices;
using System.Text;
using System.Windows.Forms;

internal sealed class FullscreenWindow : Form
{
    private const int StyleIndex = -16;
    private const int CaptionAndResizeFrame = 0x00C40000;
    private const uint NoSize = 0x0001;
    private const uint NoMove = 0x0002;
    private const uint NoZOrder = 0x0004;
    private const uint NoActivate = 0x0010;
    private const uint FrameChanged = 0x0020;
    private const uint NoOwnerZOrder = 0x0200;
    private const uint OwnerWindow = 4;
    private const int HideWindow = 0;
    private const int ShowInactiveWindow = 4;
    private const int Restore = 9;
    private const int HeaderHeight = 44;

    private readonly IntPtr emulator;
    private readonly HashSet<IntPtr> hiddenTools = new HashSet<IntPtr>();
    private readonly Timer timer = new Timer { Interval = 300 };
    private WindowPlacement originalPlacement;
    private int originalStyle;
    private bool tracking;
    private Size fittedSize;

    public FullscreenWindow(IntPtr emulator)
    {
        this.emulator = emulator;
        FormBorderStyle = FormBorderStyle.None;
        StartPosition = FormStartPosition.Manual;
        ShowInTaskbar = false;
        Bounds = Screen.FromHandle(emulator).Bounds;
        BackColor = Color.Black;
        KeyPreview = true;

        var exit = new Button
        {
            Text = "Tam ekrandan çık",
            Size = new Size(142, 32),
            Location = new Point(ClientSize.Width - 154, 6),
            Anchor = AnchorStyles.Top | AnchorStyles.Right,
            BackColor = Color.FromArgb(31, 42, 63),
            ForeColor = Color.White,
            Font = new Font("Segoe UI", 9, FontStyle.Bold),
            FlatStyle = FlatStyle.Flat,
            UseVisualStyleBackColor = false
        };
        exit.FlatAppearance.BorderSize = 0;
        exit.Click += (sender, args) => Close();
        Controls.Add(exit);
        KeyDown += (sender, args) =>
        {
            if (args.KeyCode == Keys.Escape) Close();
        };
        timer.Tick += (sender, args) => FitDisplay();
    }

    protected override void OnShown(EventArgs e)
    {
        base.OnShown(e);
        originalPlacement.Length = Marshal.SizeOf(typeof(WindowPlacement));
        if (!GetWindowPlacement(emulator, ref originalPlacement))
        {
            Close();
            return;
        }

        originalStyle = GetWindowLong(emulator, StyleIndex);
        if (IsIconic(emulator) || IsZoomed(emulator)) ShowWindow(emulator, Restore);
        SetWindowLong(emulator, StyleIndex, originalStyle & ~CaptionAndResizeFrame);
        SetWindowPos(emulator, IntPtr.Zero, 0, 0, 0, 0, NoMove | NoSize | NoActivate | FrameChanged);
        tracking = true;
        FitDisplay();
        if (IsDisposed) return;
        PlaceBackdrop();
        MarkFullscreen(true);
        SetForegroundWindow(emulator);
        timer.Start();
    }

    protected override void OnActivated(EventArgs e)
    {
        base.OnActivated(e);
        if (tracking) PlaceBackdrop();
    }

    private void PlaceBackdrop()
    {
        SetWindowPos(Handle, emulator, 0, 0, 0, 0, NoMove | NoSize | NoActivate | NoOwnerZOrder);
    }

    private void FitDisplay()
    {
        NativeRect window;
        if (!GetWindowRect(emulator, out window))
        {
            Close();
            return;
        }
        if (IsIconic(emulator)) return;

        Rectangle area = new Rectangle(Left, Top + HeaderHeight, Width, Height - HeaderHeight);
        if (window.Width <= 0 || window.Height <= 0 || area.Height <= 0) return;

        if (window.Width != fittedSize.Width || window.Height != fittedSize.Height)
        {
            double scale = Math.Min((double)area.Width / window.Width, (double)area.Height / window.Height);
            int width = Math.Max(1, (int)Math.Round(window.Width * scale));
            int height = Math.Max(1, (int)Math.Round(window.Height * scale));
            SetWindowPos(emulator, IntPtr.Zero, area.X, area.Y, width, height, NoZOrder | NoActivate | NoOwnerZOrder);
            if (!GetWindowRect(emulator, out window)) return;
            fittedSize = new Size(window.Width, window.Height);
        }

        int x = area.X + (area.Width - window.Width) / 2;
        int y = area.Y + (area.Height - window.Height) / 2;
        if (window.Left != x || window.Top != y)
            SetWindowPos(emulator, IntPtr.Zero, x, y, 0, 0, NoSize | NoZOrder | NoActivate | NoOwnerZOrder);

        uint processId;
        uint thread = GetWindowThreadProcessId(emulator, out processId);
        EnumThreadWindows(thread, (windowHandle, ignored) =>
        {
            if (GetWindow(windowHandle, OwnerWindow) == emulator && IsWindowVisible(windowHandle))
            {
                var title = new StringBuilder(32);
                GetWindowText(windowHandle, title, title.Capacity);
                if (title.ToString() == "Emulator")
                {
                    hiddenTools.Add(windowHandle);
                    ShowWindow(windowHandle, HideWindow);
                }
            }
            return true;
        }, IntPtr.Zero);
    }

    protected override void OnFormClosed(FormClosedEventArgs e)
    {
        timer.Dispose();
        if (tracking && IsWindow(emulator))
        {
            MarkFullscreen(false);
            SetWindowLong(emulator, StyleIndex, originalStyle);
            SetWindowPlacement(emulator, ref originalPlacement);
            SetWindowPos(emulator, IntPtr.Zero, 0, 0, 0, 0, NoMove | NoSize | NoActivate | FrameChanged);
            foreach (IntPtr tool in hiddenTools)
                if (GetWindow(tool, OwnerWindow) == emulator) ShowWindow(tool, ShowInactiveWindow);
        }
        tracking = false;
        base.OnFormClosed(e);
    }

    private void MarkFullscreen(bool enabled)
    {
        ITaskbarList2 taskbar = null;
        try
        {
            taskbar = (ITaskbarList2)new TaskbarList();
            taskbar.HrInit();
            taskbar.MarkFullscreenWindow(emulator, enabled);
        }
        catch (COMException)
        {
            // The window can still fill the monitor when the Windows shell is unavailable.
        }
        finally
        {
            if (taskbar != null) Marshal.ReleaseComObject(taskbar);
        }
    }

    [ComImport, Guid("56FDF344-FD6D-11D0-958A-006097C9A090")]
    private class TaskbarList { }

    [ComImport, Guid("602D4995-B13A-429B-A66E-1935E44F4317"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    private interface ITaskbarList2
    {
        void HrInit();
        void AddTab(IntPtr window);
        void DeleteTab(IntPtr window);
        void ActivateTab(IntPtr window);
        void SetActiveAlt(IntPtr window);
        void MarkFullscreenWindow(IntPtr window, [MarshalAs(UnmanagedType.Bool)] bool enabled);
    }

    [StructLayout(LayoutKind.Sequential)]
    private struct NativeRect
    {
        public int Left, Top, Right, Bottom;
        public int Width { get { return Right - Left; } }
        public int Height { get { return Bottom - Top; } }
    }

    [StructLayout(LayoutKind.Sequential)]
    private struct WindowPlacement
    {
        public int Length, Flags, ShowCommand;
        public Point MinPosition, MaxPosition;
        public NativeRect NormalPosition;
    }

    private delegate bool EnumerateWindow(IntPtr window, IntPtr parameter);

    [DllImport("user32.dll")] private static extern bool GetWindowPlacement(IntPtr window, ref WindowPlacement placement);
    [DllImport("user32.dll")] private static extern bool SetWindowPlacement(IntPtr window, ref WindowPlacement placement);
    [DllImport("user32.dll")] private static extern bool GetWindowRect(IntPtr window, out NativeRect rectangle);
    [DllImport("user32.dll")] private static extern int GetWindowLong(IntPtr window, int index);
    [DllImport("user32.dll")] private static extern int SetWindowLong(IntPtr window, int index, int value);
    [DllImport("user32.dll")] private static extern bool SetWindowPos(IntPtr window, IntPtr after, int x, int y, int width, int height, uint flags);
    [DllImport("user32.dll")] private static extern bool SetForegroundWindow(IntPtr window);
    [DllImport("user32.dll")] private static extern bool ShowWindow(IntPtr window, int command);
    [DllImport("user32.dll")] private static extern bool IsWindow(IntPtr window);
    [DllImport("user32.dll")] private static extern bool IsWindowVisible(IntPtr window);
    [DllImport("user32.dll")] private static extern bool IsIconic(IntPtr window);
    [DllImport("user32.dll")] private static extern bool IsZoomed(IntPtr window);
    [DllImport("user32.dll")] private static extern IntPtr GetWindow(IntPtr window, uint command);
    [DllImport("user32.dll")] private static extern uint GetWindowThreadProcessId(IntPtr window, out uint processId);
    [DllImport("user32.dll")] private static extern bool EnumThreadWindows(uint threadId, EnumerateWindow callback, IntPtr parameter);
    [DllImport("user32.dll", CharSet = CharSet.Unicode)]
    private static extern int GetWindowText(IntPtr window, StringBuilder title, int length);
}
