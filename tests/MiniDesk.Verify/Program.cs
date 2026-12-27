using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Text.Json;
using System.Windows;
using System.Windows.Threading;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Reflection;
using MiniDesk;

internal static class Verify
{
    private static readonly List<object> results = new();
    private static readonly List<object> metrics = new();
    private static int failures;
    private static void Check(string name, Func<bool> test)
    {
        try
        {
            bool pass = test();
            results.Add(new { name, pass });
            if (!pass) failures++;
            Console.WriteLine((pass ? "PASS " : "FAIL ") + name);
        }
        catch (Exception e) { failures++; results.Add(new { name, pass = false, error = e.Message }); Console.WriteLine("FAIL " + name + " " + e.Message); }
    }
    private static void Pump(int milliseconds)
    {
        var frame = new DispatcherFrame();
        var timer = new DispatcherTimer(DispatcherPriority.Background) { Interval = TimeSpan.FromMilliseconds(milliseconds) };
        timer.Tick += (_, _) => { timer.Stop(); frame.Continue = false; };
        timer.Start();
        Dispatcher.PushFrame(frame);
    }
    [STAThread]
    public static int Main(string[] args)
    {
        string output = Path.GetFullPath(args.Length > 0 ? args[0] : "artifacts\\reports");
        Directory.CreateDirectory(output);
        string root = Path.Combine(Path.GetTempPath(), "MiniDesk-verify-" + Guid.NewGuid().ToString("N"));
        var app = new Application { ShutdownMode = ShutdownMode.OnExplicitShutdown };
        if (args.Contains("--menu-preview"))
        {
            int status = 0;
            var menu = BlackMenuTheme.Create();
            foreach (string title in new[] { "打开", "编辑名称", "更换图标", "从面板移除" })
                menu.Items.Add(new System.Windows.Controls.MenuItem { Header = title });
            menu.Items.Add(new System.Windows.Controls.Separator());
            menu.Items.Add(new System.Windows.Controls.MenuItem { Header = "退出软件" });
            var timer = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(400) };
            timer.Tick += (_, _) =>
            {
                timer.Stop();
                try
                {
                    menu.UpdateLayout();
                    if (((System.Windows.Controls.MenuItem)menu.Items[0]).Style == null)
                        throw new Exception("Menu item style was not applied.");
                    var bitmap = new RenderTargetBitmap((int)Math.Ceiling(menu.ActualWidth), (int)Math.Ceiling(menu.ActualHeight), 96, 96, PixelFormats.Pbgra32);
                    bitmap.Render(menu);
                    var encoder = new PngBitmapEncoder();
                    encoder.Frames.Add(BitmapFrame.Create(bitmap));
                    using var stream = File.Create(Path.Combine(output, "menu-preview.png"));
                    encoder.Save(stream);
                }
                catch (Exception e) { Console.WriteLine(e); status = 1; }
                finally { menu.IsOpen = false; app.Shutdown(); }
            };
            menu.Placement = System.Windows.Controls.Primitives.PlacementMode.AbsolutePoint;
            menu.HorizontalOffset = 100;
            menu.VerticalOffset = 100;
            timer.Start();
            menu.IsOpen = true;
            app.Run();
            return status;
        }
        if (args.Contains("--theme-preview"))
        {
            int status = 0;
            try
            {
                var create = typeof(Dialogs).GetMethod("Create", BindingFlags.NonPublic | BindingFlags.Static)!;
                var generic = ((Window, System.Windows.Controls.StackPanel))create.Invoke(null, new object[] { "添加工具", 410.0 })!;
                generic.Item2.Children.Add(new System.Windows.Controls.ComboBox { ItemsSource = new[] { "程序", "文件" }, SelectedIndex = 0 });
                generic.Item1.Measure(new Size(410, double.PositiveInfinity));
                generic.Item1.Arrange(new Rect(generic.Item1.DesiredSize));
                generic.Item1.Close();
                var timer = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(400) };
                timer.Tick += (_, _) =>
                {
                    timer.Stop();
                    var window = app.Windows.Cast<Window>().First(w => w.Title == "面板设置");
                    try
                    {
                        var content = (FrameworkElement)window.Content;
                        content.UpdateLayout();
                        var bitmap = new RenderTargetBitmap((int)Math.Ceiling(content.ActualWidth), (int)Math.Ceiling(content.ActualHeight), 96, 96, PixelFormats.Pbgra32);
                        bitmap.Render(content);
                        var encoder = new PngBitmapEncoder();
                        encoder.Frames.Add(BitmapFrame.Create(bitmap));
                        using var stream = File.Create(Path.Combine(output, "theme-preview.png"));
                        encoder.Save(stream);
                    }
                    catch (Exception e) { Console.WriteLine(e); status = 1; }
                    finally { window.Close(); }
                };
                timer.Start();
                Dialogs.PanelSettings(new PanelConfig());
            }
            catch (Exception e) { Console.WriteLine(e); status = 1; }
            app.Shutdown();
            return status;
        }
        Check("默认配置及初始保存", () =>
        {
            var s = new SettingsService(root);
            var p = s.Load();
            return p.Count == 1 && p[0].Columns == 5 && p[0].IconSize == 36 && File.Exists(Path.Combine(root, "Config", "panels.json"));
        });
        Check("面板和工具往返保存及排序", () =>
        {
            var s = new SettingsService(root);
            var p = s.Load();
            p[0].Name = "测试面板";
            p[0].Items.Add(new Shortcut { Name = "网页", Target = "https://example.com", Type = ShortcutType.Web, Order = 0 });
            p.Add(new PanelConfig { Name = "隐藏面板", IsVisible = false });
            s.Save(p);
            var loaded = s.Load();
            return loaded.Count == 2 && loaded[0].Name == "测试面板" && loaded[0].Items[0].Order == 0 && !loaded[1].IsVisible;
        });
        Check("损坏配置从备份恢复", () =>
        {
            var s = new SettingsService(root);
            File.WriteAllText(Path.Combine(root, "Config", "panels.json"), "{invalid");
            var p = s.Load();
            return s.Warning != null && p.Count > 0;
        });
        Check("配置边界归一化", () =>
        {
            var p = new PanelConfig { IconSize = 1000, Columns = -1, Spacing = -5, Opacity = 10 };
            p.Normalize();
            return p.IconSize == 64 && p.Columns == 1 && p.Spacing == 0 && p.Opacity == .9;
        });
        Check("路径重复与网址验证", () => LaunchService.SameTarget(@"C:\Test\", @"c:\test") &&
            LaunchService.IsValid(ShortcutType.Web, "https://example.com") &&
            !LaunchService.IsValid(ShortcutType.Web, "file:///C:/test"));
        using (var service = new MainService(app, Path.Combine(root, "ui")))
        {
            Check("面板布局自动尺寸", () =>
            {
                var p = new PanelConfig();
                for (int i = 0; i < 6; i++) p.Items.Add(new Shortcut { Name = "网页 " + i, Target = "https://example.com/" + i, Type = ShortcutType.Web });
                var w = new PanelWindow(service, p);
                bool correct = w.Width == 5 * 36 + 4 * 6 + 24 && w.Height == 2 * 36 + 6 + 24;
                p.Items.RemoveRange(1, 5);
                w.Render();
                correct &= w.Width == 60 && w.Height == 60;
                w.Close();
                return correct;
            });
            foreach (int count in new[] { 1, 3, 5, 10 })
            {
                try
                {
                    var windows = new List<PanelWindow>();
                    for (int i = 0; i < count; i++)
                    {
                        var p = new PanelConfig { X = 100 + i * 25, Y = 100 + i * 25 };
                        for (int j = 0; j < 5; j++) p.Items.Add(new Shortcut { Name = "网页", Target = "https://example.com/" + j, Type = ShortcutType.Web });
                        var w = new PanelWindow(service, p) { ShowActivated = false, Topmost = false };
                        windows.Add(w);
                        w.Show();
                    }
                    Pump(2000);
                    GC.Collect(); GC.WaitForPendingFinalizers(); GC.Collect();
                    using var proc = Process.GetCurrentProcess();
                    proc.Refresh();
                    var cpu = proc.TotalProcessorTime;
                    var sw = Stopwatch.StartNew();
                    Pump(8000);
                    sw.Stop(); proc.Refresh();
                    double cpuPercent = (proc.TotalProcessorTime - cpu).TotalMilliseconds / sw.Elapsed.TotalMilliseconds * 100;
                    metrics.Add(new { panels = count, iconsPerPanel = 5, idleSeconds = Math.Round(sw.Elapsed.TotalSeconds, 2),
                        cpuPercentSingleCore = Math.Round(cpuPercent, 2), workingSetMiB = Math.Round(proc.WorkingSet64 / 1048576.0, 1),
                        privateMiB = Math.Round(proc.PrivateMemorySize64 / 1048576.0, 1) });
                    foreach (var w in windows) w.Close();
                    Pump(200);
                    Check(count + " 面板窗口创建", () => windows.Count == count);
                }
                catch (Exception e) { failures++; results.Add(new { name = count + " 面板测试", pass = false, error = e.Message }); }
            }
        }
        File.WriteAllText(Path.Combine(output, "verification.json"), JsonSerializer.Serialize(new
        {
            timestamp = DateTimeOffset.Now, os = Environment.OSVersion.ToString(), logicalProcessors = Environment.ProcessorCount,
            failures, results, metrics
        }, new JsonSerializerOptions { WriteIndented = true }));
        app.Shutdown();
        return failures == 0 ? 0 : 1;
    }
}
