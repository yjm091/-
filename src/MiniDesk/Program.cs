using System;
using System.Threading;
using System.Windows;

namespace MiniDesk;

public static class Program
{
    [STAThread]
    public static void Main()
    {
        using var instance = new Mutex(true, @"Local\MiniDesk.DesktopPanels", out bool created);
        if (!created) { MessageBox.Show("MiniDesk 已在运行，请使用系统托盘中的图标。", "MiniDesk"); return; }
        var app = new Application { ShutdownMode = ShutdownMode.OnExplicitShutdown };
        MainService? service = null;
        try
        {
            service = new MainService(app);
            service.Start();
            app.Run();
        }
        catch (Exception e)
        {
            MessageBox.Show("无法启动 MiniDesk：\n" + e.Message, "MiniDesk", MessageBoxButton.OK, MessageBoxImage.Error);
        }
        finally { service?.Dispose(); }
    }
}
