using System.Collections.Generic;
using System.Linq;
using System.Windows;

namespace MiniDesk;

public sealed class PanelManager
{
    private readonly MainService main;
    private readonly Dictionary<string, PanelWindow> windows = new();
    public PanelManager(MainService main) { this.main = main; }
    public void ShowVisible() { foreach (var p in main.Panels.Where(p => p.IsVisible)) Show(p); }
    private void Show(PanelConfig p)
    {
        if (windows.ContainsKey(p.Id)) return;
        var window = new PanelWindow(main, p);
        windows.Add(p.Id, window);
        window.Show();
        window.EnsureOnScreen();
    }
    public void SetVisible(PanelConfig p, bool visible)
    {
        p.IsVisible = visible;
        if (visible) Show(p);
        else if (windows.Remove(p.Id, out var w)) w.Close();
        main.Changed();
    }
    public void Create()
    {
        if (main.Panels.Count >= 10) { MessageBox.Show("最多支持 10 个面板。", "MiniDesk"); return; }
        string? name = Dialogs.Text("创建面板", "面板名称", "快捷面板 " + (main.Panels.Count + 1));
        if (name == null) return;
        var p = new PanelConfig { Name = name, X = 140 + main.Panels.Count * 24, Y = 140 + main.Panels.Count * 24 };
        main.Panels.Add(p);
        Show(p);
        main.Changed();
    }
    public void Delete(PanelConfig p)
    {
        if (MessageBox.Show("删除面板“" + p.Name + "”？原始文件会保留。", "MiniDesk", MessageBoxButton.YesNo, MessageBoxImage.Question) != MessageBoxResult.Yes) return;
        if (windows.Remove(p.Id, out var w)) w.Close();
        main.Panels.Remove(p);
        if (main.Panels.Count == 0) { var fresh = new PanelConfig(); main.Panels.Add(fresh); Show(fresh); }
        main.Changed();
    }
    public void Refresh(PanelConfig p)
    {
        p.Reindex();
        if (windows.TryGetValue(p.Id, out var w)) { w.Render(); w.EnsureOnScreen(); }
        main.Changed();
    }
    public void EnsureOnScreen() { foreach (var window in windows.Values) window.EnsureOnScreen(); }
}
