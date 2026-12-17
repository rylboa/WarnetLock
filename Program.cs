using System;
using System.IO;
using System.Windows.Forms;
using System.Diagnostics;
using System.Security.Principal;
using Microsoft.Win32;

Application.EnableVisualStyles();
Application.Run(new MainForm());

using System.Diagnostics;
using System.Security.Principal;
using Microsoft.Win32;

Application.EnableVisualStyles();
Application.Run(new MainForm());

class MainForm : Form
{
    ComboBox cmbUser = new() { Left = 20, Top = 20, Width = 260, DropDownStyle = ComboBoxStyle.DropDownList };
    Button btnLock = new() { Text = "LOCK USER", Left = 20, Top = 60, Width = 125, Height = 40 };
    Button btnUnlock = new() { Text = "UNLOCK", Left = 155, Top = 60, Width = 125, Height = 40 };
    Label lbl = new() { Left = 20, Top = 115, Width = 260, Height = 60 };

    public MainForm()
    {
        Text = "WarnetLock - Proteksi User";
        Width = 320; Height = 220;
        FormBorderStyle = FormBorderStyle.FixedDialog;
        MaximizeBox = false;

        foreach (var dir in Directory.GetDirectories(@"C:\Users"))
        {
            var name = Path.GetFileName(dir);
            if (name is not ("Public" or "Default" or "Default User" or "All Users")
                && File.Exists(Path.Combine(dir, "NTUSER.DAT")))
                cmbUser.Items.Add(name);
        }
        if (cmbUser.Items.Count > 0) cmbUser.SelectedIndex = 0;

        btnLock.Click += (_, _) => Apply(true);
        btnUnlock.Click += (_, _) => Apply(false);
        Controls.AddRange(new Control[] { cmbUser, btnLock, btnUnlock, lbl });
    }

    void Apply(bool lockUser)
    {
        if (cmbUser.SelectedItem == null) return;
        string user = cmbUser.SelectedItem.ToString()!;
        string hivePath = $@"C:\Users\{user}\NTUSER.DAT";
        string mount = "WarnetLockTemp";

        try
        {
            // Coba load hive. Kalau user lagi login, hive gagal di-load,
            // artinya kita pakai HKU\<SID> yang sudah ke-load.
            bool loaded = Run("reg", $"load HKU\\{mount} \"{hivePath}\"") == 0;
            string root = loaded ? $@"HKEY_USERS\{mount}" : GetLoggedInRoot(user);
            if (root == "") throw new Exception("User tidak ditemukan / sedang login tapi SID tidak ketemu. Logout dulu user-nya.");

            Set(root, @"Software\Microsoft\Windows\CurrentVersion\Policies\System", "DisableTaskMgr", lockUser);
            Set(root, @"Software\Microsoft\Windows\CurrentVersion\Policies\Explorer", "NoControlPanel", lockUser);
            Set(root, @"Software\Microsoft\Windows\CurrentVersion\Policies\Explorer", "NoClose", lockUser); // Hilangkan Shutdown/Restart/Sleep
            Set(root, @"Software\Microsoft\Windows\CurrentVersion\Policies\Explorer", "NoLogoff", lockUser);
            Set(root, @"Software\Policies\Microsoft\Windows\System", "DisableCMD", lockUser, lockUser ? 2 : 0);
            // 2 = CMD + .bat/.cmd diblokir total

            // Blokir PowerShell + CMD lewat DisallowRun
            string disallow = $@"{root}\Software\Microsoft\Windows\CurrentVersion\Policies\Explorer\DisallowRun";
            Set(root, @"Software\Microsoft\Windows\CurrentVersion\Policies\Explorer", "DisallowRun", lockUser);
            if (lockUser)
            {
                Registry.SetValue(disallow, "1", "powershell.exe");
                Registry.SetValue(disallow, "2", "powershell_ise.exe");
                Registry.SetValue(disallow, "3", "pwsh.exe");
                Registry.SetValue(disallow, "4", "cmd.exe");
                Registry.SetValue(disallow, "5", "WindowsTerminal.exe");
                Registry.SetValue(disallow, "6", "regedit.exe");
            }
            else
            {
                using var key = Registry.CurrentUser; // placeholder biar gak error
                try { Registry.Users.DeleteSubKeyTree($@"{mount}\Software\Microsoft\Windows\CurrentVersion\Policies\Explorer\DisallowRun", false); } catch { }
            }

            if (loaded) Run("reg", $"unload HKU\\{mount}");
            lbl.Text = lockUser
                ? $"User '{user}' TERKUNCI.\nLogout/login ulang user itu biar efeknya jalan."
                : $"User '{user}' DIBUKA.\nLogout/login ulang user itu.";
        }
        catch (Exception ex)
        {
            try { Run("reg", $"unload HKU\\{mount}"); } catch { }
            MessageBox.Show(ex.Message, "Error", MessageBoxButtons.OK, MessageBoxIcon.Error);
        }
    }

    void Set(string root, string sub, string name, bool on, int? value = null)
    {
        Registry.SetValue($@"{root}\{sub}", name, on ? (value ?? 1) : 0, RegistryValueKind.DWord);
    }

    string GetLoggedInRoot(string user)
    {
        try
        {
            var sid = (SecurityIdentifier)new NTAccount(user).Translate(typeof(SecurityIdentifier));
            return $@"HKEY_USERS\{sid.Value}";
        }
        catch { return ""; }
    }

    int Run(string exe, string args)
    {
        var p = Process.Start(new ProcessStartInfo(exe, args)
        { CreateNoWindow = true, UseShellExecute = false })!;
        p.WaitForExit();
        return p.ExitCode;
    }
}
