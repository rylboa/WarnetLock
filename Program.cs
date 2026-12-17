using System;
using System.IO;
using System.Windows.Forms;
using System.Diagnostics;
using System.Security.Principal;
using System.Security.Cryptography;
using System.Text;
using Microsoft.Win32;

Application.EnableVisualStyles();
Application.Run(new MainForm());

class MainForm : Form
{
    ComboBox cmbUser = new() { Left = 20, Top = 20, Width = 260, DropDownStyle = ComboBoxStyle.DropDownList };
    Button btnLock = new() { Text = "LOCK USER", Left = 20, Top = 60, Width = 125, Height = 40 };
    Button btnUnlock = new() { Text = "UNLOCK", Left = 155, Top = 60, Width = 125, Height = 40 };
    Button btnPass = new() { Text = "Ganti Password", Left = 20, Top = 110, Width = 260, Height = 30 };
    Label lbl = new() { Left = 20, Top = 150, Width = 260, Height = 50 };

    const string RegPath = @"HKEY_LOCAL_MACHINE\Software\WarnetLock";

    public MainForm()
    {
        Text = "WarnetLock - Proteksi User";
        Width = 320; Height = 250;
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

        btnLock.Click += (_, _) => { if (CheckPassword()) Apply(true); };
        btnUnlock.Click += (_, _) => { if (CheckPassword()) Apply(false); };
        btnPass.Click += (_, _) => ChangePassword();
        Controls.AddRange(new Control[] { cmbUser, btnLock, btnUnlock, btnPass, lbl });

        // Pertama kali jalan: belum ada password, paksa buat dulu
        if (Registry.GetValue(RegPath, "PasswordHash", null) == null)
        {
            MessageBox.Show("Pertama kali jalan. Buat password admin dulu.", "WarnetLock");
            if (!SetNewPassword()) Close();
        }
    }

    string Hash(string pass)
    {
        using var sha = SHA256.Create();
        byte[] bytes = sha.ComputeHash(Encoding.UTF8.GetBytes("WarnetLockSalt_" + pass));
        return Convert.ToHexString(bytes);
    }

    bool CheckPassword()
    {
        string? saved = Registry.GetValue(RegPath, "PasswordHash", null)?.ToString();
        if (saved == null) return SetNewPassword();

        string? input = PromptPassword("Masukkan Password Admin");
        if (input == null) return false;
        if (Hash(input) == saved) return true;

        MessageBox.Show("Password salah!", "WarnetLock", MessageBoxButtons.OK, MessageBoxIcon.Error);
        return false;
    }

    bool SetNewPassword()
    {
        string? p1 = PromptPassword("Buat Password Baru (min. 4 karakter)");
        if (string.IsNullOrEmpty(p1) || p1.Length < 4)
        {
            MessageBox.Show("Password minimal 4 karakter.", "WarnetLock");
            return false;
        }
        string? p2 = PromptPassword("Ulangi Password Baru");
        if (p1 != p2)
        {
            MessageBox.Show("Password tidak sama!", "WarnetLock", MessageBoxButtons.OK, MessageBoxIcon.Error);
            return false;
        }
        Registry.SetValue(RegPath, "PasswordHash", Hash(p1));
        MessageBox.Show("Password tersimpan. JANGAN SAMPAI LUPA!", "WarnetLock");
        return true;
    }

    void ChangePassword()
    {
        if (CheckPassword()) SetNewPassword();
    }

    string? PromptPassword(string title)
    {
        using var f = new Form
        {
            Text = title, Width = 320, Height = 160,
            FormBorderStyle = FormBorderStyle.FixedDialog,
            StartPosition = FormStartPosition.CenterParent,
            MaximizeBox = false, MinimizeBox = false
        };
        var txt = new TextBox { Left = 20, Top = 20, Width = 260, UseSystemPasswordChar = true };
        var ok = new Button { Text = "OK", Left = 115, Top = 60, Width = 80, DialogResult = DialogResult.OK };
        var cancel = new Button { Text = "Batal", Left = 200, Top = 60, Width = 80, DialogResult = DialogResult.Cancel };
        f.Controls.AddRange(new Control[] { txt, ok, cancel });
        f.AcceptButton = ok; f.CancelButton = cancel;
        return f.ShowDialog(this) == DialogResult.OK ? txt.Text : null;
    }

    void Apply(bool lockUser)
    {
        if (cmbUser.SelectedItem == null) return;
        string user = cmbUser.SelectedItem.ToString()!;
        string hivePath = $@"C:\Users\{user}\NTUSER.DAT";
        string mount = "WarnetLockTemp";

        try
        {
            bool loaded = Run("reg", $"load HKU\\{mount} \"{hivePath}\"") == 0;
            string root = loaded ? $@"HKEY_USERS\{mount}" : GetLoggedInRoot(user);
            if (root == "") throw new Exception("User tidak ditemukan. Logout dulu user-nya, lalu coba lagi.");

            Set(root, @"Software\Microsoft\Windows\CurrentVersion\Policies\System", "DisableTaskMgr", lockUser);
            Set(root, @"Software\Microsoft\Windows\CurrentVersion\Policies\Explorer", "NoControlPanel", lockUser);
            Set(root, @"Software\Microsoft\Windows\CurrentVersion\Policies\Explorer", "NoClose", lockUser);
            Set(root, @"Software\Microsoft\Windows\CurrentVersion\Policies\Explorer", "NoLogoff", lockUser);
            Set(root, @"Software\Policies\Microsoft\Windows\System", "DisableCMD", lockUser, lockUser ? 2 : 0);
            Set(root, @"Software\Microsoft\Windows\CurrentVersion\Policies\Explorer", "DisallowRun", lockUser);

            if (lockUser)
            {
                string disallow = $@"{root}\Software\Microsoft\Windows\CurrentVersion\Policies\Explorer\DisallowRun";
                Registry.SetValue(disallow, "1", "powershell.exe");
                Registry.SetValue(disallow, "2", "powershell_ise.exe");
                Registry.SetValue(disallow, "3", "pwsh.exe");
                Registry.SetValue(disallow, "4", "cmd.exe");
                Registry.SetValue(disallow, "5", "WindowsTerminal.exe");
                Registry.SetValue(disallow, "6", "regedit.exe");
            }

            if (loaded) Run("reg", $"unload HKU\\{mount}");
            lbl.Text = lockUser
                ? $"User '{user}' TERKUNCI.\nLogout/login ulang user itu."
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
