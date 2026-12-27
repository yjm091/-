using System;
using System.Diagnostics;
using System.IO;
using System.Reflection;
using System.Threading;
using System.Windows.Forms;
using Microsoft.Win32;

namespace MiniDeskSetup;

internal static class Program
{
    private static readonly string InstallDir = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "Programs", "MiniDesk");
    private const string RegistryPath = @"Software\Microsoft\Windows\CurrentVersion\Uninstall\MiniDesk.DesktopPanels";
    private static string DesktopLink => Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.DesktopDirectory), "MiniDesk.lnk");
    private static string StartLink => Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.Programs), "MiniDesk.lnk");
    [STAThread]
    private static void Main(string[] args)
    {
        Application.EnableVisualStyles();
        Application.SetCompatibleTextRenderingDefault(false);
        if (args.Length > 0 && args[0] == "--uninstall")
        {
            if (MessageBox.Show("卸载 MiniDesk？面板配置将保留。", "MiniDesk 卸载", MessageBoxButtons.YesNo, MessageBoxIcon.Question) != DialogResult.Yes) return;
            try
            {
                string temp = Path.Combine(Path.GetTempPath(), "MiniDesk-Uninstall-" + Guid.NewGuid().ToString("N") + ".exe");
                File.Copy(Environment.ProcessPath!, temp);
                Process.Start(new ProcessStartInfo(temp) { UseShellExecute = false, Arguments = "--finish-uninstall " + Environment.ProcessId });
            }
            catch (Exception e) { MessageBox.Show(e.Message, "卸载失败"); }
            return;
        }
        if (args.Length == 2 && args[0] == "--finish-uninstall")
        {
            try
            {
                if (int.TryParse(args[1], out int pid)) { try { using var p = Process.GetProcessById(pid); p.WaitForExit(10000); } catch (ArgumentException) { } }
                DeleteFile(Path.Combine(InstallDir, "MiniDesk.exe"));
                DeleteFile(Path.Combine(InstallDir, "MiniDesk-Setup.exe"));
                DeleteFile(DesktopLink);
                DeleteFile(StartLink);
                if (Directory.Exists(InstallDir) && Directory.GetFileSystemEntries(InstallDir).Length == 0) Directory.Delete(InstallDir);
                Registry.CurrentUser.DeleteSubKeyTree(RegistryPath, false);
                MessageBox.Show("MiniDesk 已卸载。", "MiniDesk");
            }
            catch (Exception e) { MessageBox.Show("请先退出 MiniDesk。\n" + e.Message, "卸载失败"); }
            return;
        }
        using var form = new Form { Text = "MiniDesk 安装", Width = 430, Height = 225, FormBorderStyle = FormBorderStyle.FixedDialog, MaximizeBox = false, MinimizeBox = false, StartPosition = FormStartPosition.CenterScreen };
        var title = new Label { Text = "MiniDesk 桌面快捷面板", Left = 20, Top = 17, Width = 380, Height = 26, Font = new System.Drawing.Font("Microsoft YaHei UI", 13, System.Drawing.FontStyle.Bold) };
        var info = new Label { Text = "安装到当前用户的应用目录。需要 .NET 8 Windows Desktop Runtime。", Left = 20, Top = 51, Width = 375, Height = 40 };
        var launch = new CheckBox { Text = "安装后启动 MiniDesk", Left = 20, Top = 96, Width = 250, Checked = true };
        var install = new Button { Text = "安装", Left = 224, Top = 133, Width = 80 };
        var cancel = new Button { Text = "取消", Left = 314, Top = 133, Width = 80, DialogResult = DialogResult.Cancel };
        form.Controls.AddRange(new Control[] { title, info, launch, install, cancel });
        form.CancelButton = cancel;
        install.Click += (_, _) =>
        {
            try
            {
                Directory.CreateDirectory(InstallDir);
                string exe = Path.Combine(InstallDir, "MiniDesk.exe");
                string setup = Path.Combine(InstallDir, "MiniDesk-Setup.exe");
                using (var payload = Assembly.GetExecutingAssembly().GetManifestResourceStream("MiniDesk.Payload.exe") ?? throw new IOException("缺少程序文件。"))
                using (var output = File.Create(exe)) payload.CopyTo(output);
                if (!string.Equals(Environment.ProcessPath, setup, StringComparison.OrdinalIgnoreCase)) File.Copy(Environment.ProcessPath!, setup, true);
                CreateLink(DesktopLink, exe);
                CreateLink(StartLink, exe);
                using var key = Registry.CurrentUser.CreateSubKey(RegistryPath);
                key.SetValue("DisplayName", "MiniDesk");
                key.SetValue("DisplayVersion", "1.0.0");
                key.SetValue("InstallLocation", InstallDir);
                key.SetValue("DisplayIcon", exe);
                key.SetValue("UninstallString", "\"" + setup + "\" --uninstall");
                if (launch.Checked) Process.Start(new ProcessStartInfo(exe) { UseShellExecute = true });
                MessageBox.Show(form, "安装完成。", "MiniDesk");
                form.Close();
            }
            catch (Exception e) { MessageBox.Show(form, "安装失败，请先退出正在运行的 MiniDesk。\n" + e.Message, "MiniDesk"); }
        };
        Application.Run(form);
    }
    private static void DeleteFile(string path) { if (File.Exists(path)) File.Delete(path); }
    private static void CreateLink(string path, string target)
    {
        var type = Type.GetTypeFromProgID("WScript.Shell") ?? throw new IOException("无法创建快捷方式。");
        dynamic shell = Activator.CreateInstance(type)!;
        dynamic link = shell.CreateShortcut(path);
        link.TargetPath = target;
        link.WorkingDirectory = InstallDir;
        link.Save();
        System.Runtime.InteropServices.Marshal.FinalReleaseComObject(link);
        System.Runtime.InteropServices.Marshal.FinalReleaseComObject(shell);
    }
}
