using System;
using System.Collections.Generic;
using System.Windows;
using Microsoft.Win32;

namespace MiniDesk;

public sealed class MainService : IDisposable
{
    private readonly Application app;
    private readonly SettingsService settings;
    private readonly TrayService tray;
    private readonly PanelManager panels;
    private bool exiting;
    public IconService Icons { get; }
    public ShortcutManager Shortcuts { get; }
    public List<PanelConfig> Panels { get; }
    public MainService(Application app, string? dataRoot = null)
    {
        this.app = app;
        settings = new SettingsService(dataRoot);
        Panels = settings.Load();
        Icons = new IconService(settings.IconDirectory);
        Shortcuts = new ShortcutManager(this);
        panels = new PanelManager(this);
        tray = new TrayService(this);
    }
    public void Start()
    {
        panels.ShowVisible();
        tray.Update();
        tray.Visible = true;
        SystemEvents.DisplaySettingsChanged += DisplayChanged;
        if (settings.Warning != null) MessageBox.Show(settings.Warning, "MiniDesk");
    }
    private void DisplayChanged(object? sender, EventArgs e) => app.Dispatcher.BeginInvoke(new Action(() =>
    {
        panels.EnsureOnScreen();
        Save();
    }));
    public void Save()
    {
        try { settings.Save(Panels); }
        catch (Exception e) when (e is System.IO.IOException or UnauthorizedAccessException)
        { MessageBox.Show("配置保存失败：\n" + e.Message, "MiniDesk"); }
    }
    public void Changed() { Save(); tray.Update(); }
    public void SetVisible(PanelConfig p, bool visible) => panels.SetVisible(p, visible);
    public void Create() => panels.Create();
    public void Delete(PanelConfig p) => panels.Delete(p);
    public void Refresh(PanelConfig p) => panels.Refresh(p);
    public void Settings(PanelConfig p) { if (Dialogs.PanelSettings(p)) Refresh(p); }
    public void Exit()
    {
        if (exiting) return;
        exiting = true;
        Save();
        tray.Visible = false;
        app.Shutdown();
    }
    public void Dispose()
    {
        SystemEvents.DisplaySettingsChanged -= DisplayChanged;
        tray.Dispose();
    }
}
