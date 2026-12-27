using System;
using System.Diagnostics;
using System.IO;

namespace MiniDesk;

public static class LaunchService
{
    public static bool IsValid(ShortcutType type, string target)
    {
        if (string.IsNullOrWhiteSpace(target)) return false;
        if (type == ShortcutType.Web)
            return Uri.TryCreate(target, UriKind.Absolute, out var uri) && (uri.Scheme == Uri.UriSchemeHttp || uri.Scheme == Uri.UriSchemeHttps);
        if (type == ShortcutType.Folder) return Directory.Exists(target);
        return File.Exists(target);
    }
    public static void Open(Shortcut item)
    {
        if (!IsValid(item.Type, item.Target)) throw new FileNotFoundException("目标不存在或网址无效，请检查快捷入口。", item.Target);
        Process.Start(new ProcessStartInfo(item.Target) { UseShellExecute = true });
    }
    public static bool SameTarget(string a, string b) => string.Equals(a.Trim().TrimEnd('\\', '/'), b.Trim().TrimEnd('\\', '/'), StringComparison.OrdinalIgnoreCase);
}
