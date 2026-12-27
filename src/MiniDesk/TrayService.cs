using System.Windows.Forms;
using System;
using System.Drawing;

namespace MiniDesk;

public sealed class TrayService : System.IDisposable
{
    private readonly MainService main;
    private readonly NotifyIcon tray;
    private readonly Icon? appIcon;
    public TrayService(MainService main)
    {
        this.main = main;
        try { appIcon = Icon.ExtractAssociatedIcon(Environment.ProcessPath!); }
        catch (Exception e) when (e is ArgumentException or System.ComponentModel.Win32Exception) { }
        tray = new NotifyIcon { Text = "MiniDesk 快捷面板", Icon = appIcon ?? SystemIcons.Application };
        tray.DoubleClick += (_, _) => { foreach (var p in main.Panels) if (!p.IsVisible) main.SetVisible(p, true); };
    }
    public bool Visible { set => tray.Visible = value; }
    public void Update()
    {
        var old = tray.ContextMenuStrip;
        var menu = new ContextMenuStrip();
        menu.Renderer = new WinterRenderer();
        menu.ForeColor = Color.White;
        menu.BackColor = Color.FromArgb(24, 24, 24);
        menu.Items.Add("创建面板", null, (_, _) => main.Create());
        menu.Items.Add(new ToolStripSeparator());
        foreach (var p in main.Panels)
        {
            var sub = new ToolStripMenuItem(p.Name);
            var toggle = new ToolStripMenuItem("显示面板") { Checked = p.IsVisible };
            toggle.Click += (_, _) => main.SetVisible(p, !p.IsVisible);
            sub.DropDownItems.Add(toggle);
            sub.DropDownItems.Add("面板设置", null, (_, _) => main.Settings(p));
            sub.DropDownItems.Add("删除面板", null, (_, _) => main.Delete(p));
            menu.Items.Add(sub);
        }
        menu.Items.Add(new ToolStripSeparator());
        menu.Items.Add("显示所有面板", null, (_, _) => { foreach (var p in main.Panels) if (!p.IsVisible) main.SetVisible(p, true); });
        menu.Items.Add("退出 MiniDesk", null, (_, _) => main.Exit());
        tray.ContextMenuStrip = menu;
        old?.Dispose();
    }
    public void Dispose() { tray.Visible = false; tray.ContextMenuStrip?.Dispose(); tray.Dispose(); appIcon?.Dispose(); }

    private sealed class WinterRenderer : ToolStripProfessionalRenderer
    {
        public WinterRenderer() : base(new WinterColors()) { }
        protected override void OnRenderItemText(ToolStripItemTextRenderEventArgs e)
        {
            e.TextColor = Color.White;
            base.OnRenderItemText(e);
        }
    }
    private sealed class WinterColors : ProfessionalColorTable
    {
        private static Color Gray(int value) => Color.FromArgb(value, value, value);
        public override Color ToolStripDropDownBackground => Gray(24);
        public override Color MenuBorder => Gray(85);
        public override Color MenuItemBorder => Gray(110);
        public override Color MenuItemSelected => Gray(62);
        public override Color MenuItemSelectedGradientBegin => Gray(62);
        public override Color MenuItemSelectedGradientEnd => Gray(62);
        public override Color MenuItemPressedGradientBegin => Gray(46);
        public override Color MenuItemPressedGradientEnd => Gray(46);
        public override Color ImageMarginGradientBegin => Gray(24);
        public override Color ImageMarginGradientMiddle => Gray(24);
        public override Color ImageMarginGradientEnd => Gray(24);
        public override Color SeparatorDark => Gray(75);
        public override Color SeparatorLight => Gray(38);
        public override Color CheckBackground => Gray(70);
        public override Color CheckSelectedBackground => Gray(85);
        public override Color CheckPressedBackground => Gray(55);
    }
}
