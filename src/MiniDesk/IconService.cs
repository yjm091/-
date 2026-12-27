using System;
using System.Collections.Generic;
using System.IO;
using System.Runtime.InteropServices;
using System.Security.Cryptography;
using System.Text;
using System.Windows;
using System.Windows.Interop;
using System.Windows.Media;
using System.Windows.Media.Imaging;

namespace MiniDesk;

public sealed class IconService
{
    private readonly string directory;
    private readonly Dictionary<string, ImageSource> memory = new();
    public IconService(string directory) { this.directory = directory; }
    [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Unicode)]
    private struct ShellFileInfo
    {
        public IntPtr Icon;
        public int IconIndex;
        public uint Attributes;
        [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 260)] public string DisplayName;
        [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 80)] public string TypeName;
    }
    [DllImport("shell32.dll", CharSet = CharSet.Unicode)]
    private static extern IntPtr SHGetFileInfo(string path, uint attributes, out ShellFileInfo info, uint size, uint flags);
    [DllImport("user32.dll")]
    private static extern bool DestroyIcon(IntPtr icon);

    public ImageSource Get(Shortcut item)
    {
        string source = !string.IsNullOrWhiteSpace(item.IconPath) ? item.IconPath : item.Target;
        string stamp = "";
        try { if (File.Exists(source)) stamp = File.GetLastWriteTimeUtc(source).Ticks.ToString(); } catch (IOException) { }
        string key = Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(source + "|" + stamp + "|" + item.Type)));
        item.CachedIconPath = Path.Combine(directory, key + ".png");
        if (memory.TryGetValue(key, out var cached)) return cached;
        string path = item.CachedIconPath;
        ImageSource? image = TryLoad(path);
        if (image == null)
        {
            image = item.IconPath != null ? TryLoad(item.IconPath) : null;
            if (image == null)
            {
                string shellPath = item.Type == ShortcutType.Web ? "page.html" : item.Target;
                uint flags = 0x100 | 0x0; // SHGFI_ICON | SHGFI_LARGEICON
                uint attributes = 0;
                if (!File.Exists(shellPath) && !Directory.Exists(shellPath))
                {
                    flags |= 0x10; // SHGFI_USEFILEATTRIBUTES
                    attributes = item.Type == ShortcutType.Folder ? 0x10u : 0x80u;
                }
                try
                {
                    if (SHGetFileInfo(shellPath, attributes, out var info, (uint)Marshal.SizeOf<ShellFileInfo>(), flags) != IntPtr.Zero && info.Icon != IntPtr.Zero)
                    {
                        try
                        {
                            var bitmap = Imaging.CreateBitmapSourceFromHIcon(info.Icon, Int32Rect.Empty, BitmapSizeOptions.FromEmptyOptions());
                            bitmap.Freeze();
                            image = bitmap;
                        }
                        finally { DestroyIcon(info.Icon); }
                    }
                }
                catch (Exception e) when (e is ArgumentException or System.ComponentModel.Win32Exception) { }
            }
            image ??= Fallback();
            try
            {
                if (image is BitmapSource bitmap)
                {
                    var encoder = new PngBitmapEncoder();
                    encoder.Frames.Add(BitmapFrame.Create(bitmap));
                    using var stream = File.Create(path);
                    encoder.Save(stream);
                }
            }
            catch (Exception e) when (e is IOException or UnauthorizedAccessException) { }
        }
        memory[key] = image;
        return image;
    }
    private static BitmapImage? TryLoad(string path)
    {
        try
        {
            if (!File.Exists(path)) return null;
            using var stream = File.OpenRead(path);
            var bitmap = new BitmapImage();
            bitmap.BeginInit();
            bitmap.CacheOption = BitmapCacheOption.OnLoad;
            bitmap.StreamSource = stream;
            bitmap.EndInit();
            bitmap.Freeze();
            return bitmap;
        }
        catch (Exception e) when (e is IOException or NotSupportedException or ArgumentException or System.Runtime.InteropServices.COMException or UnauthorizedAccessException) { return null; }
    }
    private static ImageSource Fallback()
    {
        var group = new DrawingGroup();
        using (var dc = group.Open())
        {
            dc.DrawRoundedRectangle(Brushes.SlateGray, null, new Rect(3, 3, 26, 26), 6, 6);
            dc.DrawRectangle(Brushes.White, null, new Rect(10, 14, 12, 3));
        }
        group.Freeze();
        var drawing = new DrawingImage(group);
        drawing.Freeze();
        return drawing;
    }
}
