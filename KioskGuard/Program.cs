using System;
using System.Diagnostics;
using System.Runtime.InteropServices;
using System.Windows.Forms;

Application.EnableVisualStyles();
Application.Run(new GuardForm());

class GuardForm : Form
{
    const string Url = "https://www.youtube.com/";
    const string EdgePath = @"C:\Program Files\BraveSoftware\Brave-Browser\Application\brave.exe";
    Process? edge;
    IntPtr hookId = IntPtr.Zero;
    LowLevelKeyboardProc proc;

    public GuardForm()
    {
        proc = HookCallback;
        hookId = SetHook(proc);
        ShowInTaskbar = false;
        WindowState = FormWindowState.Minimized;
        Visible = false;

        LaunchEdge();
        var timer = new System.Windows.Forms.Timer { Interval = 1000 };
        timer.Tick += (_, _) => { if (edge == null || edge.HasExited) LaunchEdge(); };
        timer.Start();
    }

    void LaunchEdge()
    {
        try
        {
            edge = Process.Start(new ProcessStartInfo(EdgePath,
                $"--kiosk {Url} --edge-kiosk-type=fullscreen --no-first-run --disable-features=Translate")
            { UseShellExecute = false });
        }
        catch (Exception ex) { MessageBox.Show("Edge tidak ketemu: " + ex.Message); }
    }

    IntPtr HookCallback(int nCode, IntPtr wParam, IntPtr lParam)
    {
        if (nCode >= 0 && (wParam == (IntPtr)0x0100 || wParam == (IntPtr)0x0104)) // WM_KEYDOWN / WM_SYSKEYDOWN
        {
            int vk = Marshal.ReadInt32(lParam);
            bool alt = (GetAsyncKeyState(0x12) & 0x8000) != 0;   // Alt
            bool ctrl = (GetAsyncKeyState(0x11) & 0x8000) != 0;  // Ctrl

            bool block =
                (alt && vk == 0x73) ||   // Alt+F4
                (alt && vk == 0x09) ||   // Alt+Tab
                (alt && vk == 0x1B) ||   // Alt+Esc
                (ctrl && vk == 0x1B) ||  // Ctrl+Esc (Start Menu)
                vk == 0x5B || vk == 0x5C; // Tombol Win kiri/kanan

            if (block) return (IntPtr)1; // Telan tombolnya, jangan diteruskan
        }
        return CallNextHookEx(hookId, nCode, wParam, lParam);
    }

    IntPtr SetHook(LowLevelKeyboardProc proc)
    {
        using var cur = Process.GetCurrentProcess();
        using var mod = cur.MainModule!;
        return SetWindowsHookEx(13, proc, GetModuleHandle(mod.ModuleName), 0); // 13 = WH_KEYBOARD_LL
    }

    protected override void OnFormClosing(FormClosingEventArgs e)
    {
        if (hookId != IntPtr.Zero) UnhookWindowsHookEx(hookId);
        base.OnFormClosing(e);
    }

    delegate IntPtr LowLevelKeyboardProc(int nCode, IntPtr wParam, IntPtr lParam);
    [DllImport("user32.dll")] static extern IntPtr SetWindowsHookEx(int id, LowLevelKeyboardProc lpfn, IntPtr hMod, uint dwThreadId);
    [DllImport("user32.dll")] static extern bool UnhookWindowsHookEx(IntPtr hhk);
    [DllImport("user32.dll")] static extern IntPtr CallNextHookEx(IntPtr hhk, int nCode, IntPtr wParam, IntPtr lParam);
    [DllImport("kernel32.dll")] static extern IntPtr GetModuleHandle(string lpModuleName);
    [DllImport("user32.dll")] static extern short GetAsyncKeyState(int vKey);
}
