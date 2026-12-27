using System;
using System.Windows;

namespace MiniDesk;

public sealed class ShortcutManager
{
    private readonly MainService main;
    public ShortcutManager(MainService main) { this.main = main; }
    public void Add(PanelConfig panel)
    {
        var item = Dialogs.AddShortcut();
        if (item == null) return;
        if (panel.Items.Exists(i => LaunchService.SameTarget(i.Target, item.Target)))
        { MessageBox.Show("此面板已包含该路径或网址。", "MiniDesk"); return; }
        panel.Items.Add(item);
        main.Refresh(panel);
    }
    public void Open(Shortcut item)
    {
        try { LaunchService.Open(item); }
        catch (Exception e) { MessageBox.Show("无法打开快捷入口：\n" + e.Message, "MiniDesk", MessageBoxButton.OK, MessageBoxImage.Warning); }
    }
    public void Rename(PanelConfig panel, Shortcut item)
    {
        string? name = Dialogs.Text("编辑名称", "工具名称", item.Name);
        if (name != null) { item.Name = name; main.Refresh(panel); }
    }
    public void ChangeIcon(PanelConfig panel, Shortcut item)
    {
        string? path = Dialogs.IconFile();
        if (path != null) { item.IconPath = path; main.Refresh(panel); }
    }
    public void Remove(PanelConfig panel, Shortcut item) { panel.Items.Remove(item); main.Refresh(panel); }
}
