using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace MiniDesk;

public sealed class SettingsService
{
    public string Root { get; }
    public string IconDirectory => Path.Combine(Root, "Cache", "Icons");
    private string ConfigDirectory => Path.Combine(Root, "Config");
    private readonly JsonSerializerOptions json = new() { WriteIndented = true, PropertyNameCaseInsensitive = true, Converters = { new JsonStringEnumConverter() } };
    public string? Warning { get; private set; }
    public SettingsService(string? root = null)
    {
        Root = root ?? Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "MiniDesk");
        Directory.CreateDirectory(ConfigDirectory);
        Directory.CreateDirectory(IconDirectory);
    }
    public List<PanelConfig> Load()
    {
        string path = Path.Combine(ConfigDirectory, "panels.json");
        List<PanelConfig>? panels = Read<List<PanelConfig>>(path);
        if (panels == null && File.Exists(path))
        {
            panels = Read<List<PanelConfig>>(path + ".bak");
            Warning = panels != null ? "配置已从备份恢复。" : "配置和备份无法读取，已使用默认面板。";
            try { File.Copy(path, path + ".invalid-" + DateTime.Now.ToString("yyyyMMddHHmmssfff")); } catch (IOException) { }
            if (panels != null) WriteAtomic(path, panels, false);
        }
        if (panels == null || panels.Count == 0) panels = new() { new PanelConfig() };
        panels = panels.Where(p => p != null).Take(10).ToList();
        if (panels.Count == 0) panels.Add(new PanelConfig());
        var ids = new HashSet<string>(StringComparer.Ordinal);
        foreach (var panel in panels)
        {
            if (string.IsNullOrWhiteSpace(panel.Id) || !ids.Add(panel.Id))
            { panel.Id = Guid.NewGuid().ToString("N"); ids.Add(panel.Id); }
            panel.Normalize();
        }
        if (!File.Exists(path) || Warning != null) WriteAtomic(path, panels, false);
        string appPath = Path.Combine(ConfigDirectory, "appsettings.json");
        if (Read<AppSettings>(appPath) == null) WriteAtomic(appPath, new AppSettings(), false);
        return panels;
    }
    private T? Read<T>(string path) where T : class
    {
        try { return File.Exists(path) ? JsonSerializer.Deserialize<T>(File.ReadAllText(path), json) : null; }
        catch (Exception e) when (e is IOException or JsonException or UnauthorizedAccessException) { return null; }
    }
    private void WriteAtomic<T>(string path, T value, bool backup)
    {
        string temp = path + ".tmp";
        File.WriteAllText(temp, JsonSerializer.Serialize(value, json));
        if (File.Exists(path)) File.Replace(temp, path, backup ? path + ".bak" : null);
        else File.Move(temp, path);
    }
    public void Save(List<PanelConfig> panels) => WriteAtomic(Path.Combine(ConfigDirectory, "panels.json"), panels, true);
}
