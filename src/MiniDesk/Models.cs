using System;
using System.Collections.Generic;
using System.Linq;

namespace MiniDesk;

public enum ShortcutType { Program, File, Folder, Web }

public sealed class Shortcut
{
    public string Id { get; set; } = Guid.NewGuid().ToString("N");
    public string Name { get; set; } = "";
    public string Target { get; set; } = "";
    public ShortcutType Type { get; set; }
    public string? IconPath { get; set; }
    public string? CachedIconPath { get; set; }
    public int Order { get; set; }
}

public sealed class PanelConfig
{
    public string Id { get; set; } = Guid.NewGuid().ToString("N");
    public string Name { get; set; } = "快捷面板";
    public double X { get; set; } = 100;
    public double Y { get; set; } = 100;
    public double Opacity { get; set; } = 0.30;
    public int IconSize { get; set; } = 36;
    public int Spacing { get; set; } = 6;
    public int Columns { get; set; } = 5;
    public bool Topmost { get; set; } = true;
    public bool IsVisible { get; set; } = true;
    public List<Shortcut> Items { get; set; } = new();
    public void Normalize()
    {
        Name = string.IsNullOrWhiteSpace(Name) ? "快捷面板" : Name;
        Opacity = double.IsFinite(Opacity) ? Math.Clamp(Opacity, 0.15, 0.90) : 0.30;
        IconSize = Math.Clamp(IconSize, 24, 64);
        Spacing = Math.Clamp(Spacing, 0, 20);
        Columns = Math.Clamp(Columns, 1, 10);
        if (!double.IsFinite(X)) X = 100;
        if (!double.IsFinite(Y)) Y = 100;
        Items ??= new();
        Items = Items.Where(i => i != null && !string.IsNullOrWhiteSpace(i.Target)).OrderBy(i => i.Order).ToList();
        Reindex();
    }
    public void Reindex() { for (int i = 0; i < Items.Count; i++) Items[i].Order = i; }
    public void ResetAppearance() { Opacity = .30; IconSize = 36; Spacing = 6; Columns = 5; Topmost = true; }
}

public sealed class AppSettings
{
    public int Version { get; set; } = 1;
}
