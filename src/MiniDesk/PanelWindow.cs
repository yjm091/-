using System;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Data;
using System.Windows.Input;
using System.Windows.Media;

namespace MiniDesk;

public sealed class PanelWindow : Window
{
    private readonly MainService main;
    private readonly PanelConfig panel;
    private readonly PanelViewModel viewModel;
    private readonly Grid surface = new();
    private readonly Canvas canvas = new();
    private Point dragStart;
    private Point windowStart;
    private bool moving;
    public PanelWindow(MainService main, PanelConfig panel)
    {
        this.main = main;
        this.panel = panel;
        viewModel = new PanelViewModel(main, panel);
        DataContext = viewModel;
        SetBinding(TitleProperty, new Binding(nameof(PanelViewModel.Name)));
        WindowStyle = WindowStyle.None;
        AllowsTransparency = true;
        Background = Brushes.Transparent;
        ResizeMode = ResizeMode.NoResize;
        ShowInTaskbar = false;
        WindowStartupLocation = WindowStartupLocation.Manual;
        Left = panel.X;
        Top = panel.Y;
        Content = surface;
        MouseLeftButtonDown += StartMove;
        MouseMove += MovePanel;
        MouseLeftButtonUp += EndMove;
        LostMouseCapture += (_, _) => { if (moving) { moving = false; SavePosition(); } };
        Render();
    }
    private static MenuItem ActionItem(string title, ICommand command, object? parameter = null)
    {
        return new MenuItem { Header = title, Command = command, CommandParameter = parameter };
    }
    private static ContextMenu WinterMenu()
    {
        var menu = new ContextMenu
        {
            Background = new SolidColorBrush(Color.FromRgb(24, 24, 24)),
            Foreground = Brushes.White,
            BorderBrush = new SolidColorBrush(Color.FromRgb(90, 90, 90)),
            BorderThickness = new Thickness(1)
        };
        menu.Resources[SystemColors.HighlightBrushKey] = new SolidColorBrush(Color.FromRgb(65, 65, 65));
        menu.Resources[SystemColors.HighlightTextBrushKey] = Brushes.White;
        menu.Resources[SystemColors.MenuBrushKey] = new SolidColorBrush(Color.FromRgb(24, 24, 24));
        menu.Resources[SystemColors.MenuTextBrushKey] = Brushes.White;
        return menu;
    }
    private ContextMenu PanelMenu()
    {
        var menu = WinterMenu();
        menu.Items.Add(ActionItem("添加工具", viewModel.AddCommand));
        menu.Items.Add(ActionItem("创建新面板", viewModel.CreateCommand));
        menu.Items.Add(ActionItem("面板设置", viewModel.SettingsCommand));
        menu.Items.Add(ActionItem("隐藏面板", viewModel.HideCommand));
        menu.Items.Add(new Separator());
        menu.Items.Add(ActionItem("退出软件", viewModel.ExitCommand));
        return menu;
    }
    private ContextMenu ItemMenu(Shortcut item)
    {
        var menu = WinterMenu();
        menu.Items.Add(ActionItem("打开", viewModel.OpenCommand, item));
        menu.Items.Add(ActionItem("编辑名称", viewModel.RenameCommand, item));
        menu.Items.Add(ActionItem("更换图标", viewModel.ChangeIconCommand, item));
        menu.Items.Add(ActionItem("从面板移除", viewModel.RemoveCommand, item));
        return menu;
    }
    public void Render()
    {
        Topmost = panel.Topmost;
        viewModel.NotifyChanges();
        if (canvas.Parent is Grid oldContent) oldContent.Children.Remove(canvas);
        surface.Children.Clear();
        canvas.Children.Clear();
        int count = Math.Max(1, panel.Items.Count);
        int columns = Math.Min(panel.Columns, count);
        int rows = (count + columns - 1) / columns;
        double size = panel.IconSize, gap = panel.Spacing;
        double cw = columns * size + (columns - 1) * gap;
        double ch = rows * size + (rows - 1) * gap;
        Width = cw + 24;
        Height = ch + 24;
        byte alpha = (byte)Math.Round(panel.Opacity * 255);
        foreach (int inset in new[] { 4, 5 })
        {
            surface.Children.Add(new Border
            {
                Margin = new Thickness(inset, inset + 1, inset, inset - 1),
                CornerRadius = new CornerRadius(16 - (inset - 4)),
                Background = new SolidColorBrush(Color.FromArgb((byte)(inset == 4 ? 12 : 22), 0, 0, 0)),
                IsHitTestVisible = false
            });
        }
        var background = new Border
        {
            Margin = new Thickness(6),
            CornerRadius = new CornerRadius(14),
            Background = new SolidColorBrush(Color.FromArgb(alpha, 0, 0, 0)),
            BorderBrush = new SolidColorBrush(Color.FromArgb(85, 255, 255, 255)),
            BorderThickness = new Thickness(1)
        };
        surface.Children.Add(background);
        var snow = new Grid { Margin = new Thickness(6), IsHitTestVisible = false };
        var cornerFlake = Dialogs.SnowflakeShape(15, .35);
        cornerFlake.HorizontalAlignment = HorizontalAlignment.Right;
        cornerFlake.VerticalAlignment = VerticalAlignment.Top;
        cornerFlake.Margin = new Thickness(0, 4, 4, 0);
        snow.Children.Add(cornerFlake);
        if (cw > 90)
        {
            var lowerFlake = Dialogs.SnowflakeShape(11, .25);
            lowerFlake.HorizontalAlignment = HorizontalAlignment.Left;
            lowerFlake.VerticalAlignment = VerticalAlignment.Bottom;
            lowerFlake.Margin = new Thickness(4, 0, 0, 4);
            snow.Children.Add(lowerFlake);
        }
        surface.Children.Add(snow);
        var content = new Grid { Margin = new Thickness(12), Background = Brushes.Transparent };
        canvas.Width = cw;
        canvas.Height = ch;
        content.Children.Add(canvas);
        surface.Children.Add(content);
        ContextMenu = PanelMenu();
        ToolTip = panel.Name;
        if (panel.Items.Count == 0)
        {
            var add = new Border
            {
                Width = size, Height = size, CornerRadius = new CornerRadius(8),
                Background = new SolidColorBrush(Color.FromArgb(65, 255, 255, 255)),
                Child = new TextBlock { Text = "+", FontSize = size * .65, Foreground = Brushes.White, HorizontalAlignment = HorizontalAlignment.Center, VerticalAlignment = VerticalAlignment.Center },
                ToolTip = "添加工具", Cursor = Cursors.Hand
            };
            add.MouseLeftButtonDown += (_, e) => { e.Handled = true; viewModel.AddCommand.Execute(null); };
            canvas.Children.Add(add);
            return;
        }
        for (int index = 0; index < panel.Items.Count; index++)
        {
            var item = panel.Items[index];
            var tile = new Border
            {
                Width = size, Height = size, CornerRadius = new CornerRadius(7),
                Background = Brushes.Transparent, ToolTip = item.Name, ContextMenu = ItemMenu(item),
                Child = new Image { Source = main.Icons.Get(item), Width = size - 2, Height = size - 2, Stretch = Stretch.Uniform, SnapsToDevicePixels = true }
            };
            Canvas.SetLeft(tile, (index % columns) * (size + gap));
            Canvas.SetTop(tile, (index / columns) * (size + gap));
            canvas.Children.Add(tile);
            AttachTile(tile, item);
        }
    }
    private void AttachTile(Border tile, Shortcut item)
    {
        Point start = default;
        bool pressed = false, dragging = false;
        tile.MouseEnter += (_, _) => tile.Background = new SolidColorBrush(Color.FromArgb(45, 255, 255, 255));
        tile.MouseLeave += (_, _) => { if (!pressed) tile.Background = Brushes.Transparent; };
        tile.MouseLeftButtonDown += (_, e) =>
        {
            e.Handled = true;
            if (e.ClickCount == 2) { viewModel.OpenCommand.Execute(item); return; }
            start = e.GetPosition(canvas);
            pressed = true;
            dragging = false;
            tile.CaptureMouse();
        };
        tile.MouseMove += (_, e) =>
        {
            if (!pressed || e.LeftButton != MouseButtonState.Pressed) return;
            if ((e.GetPosition(canvas) - start).Length > SystemParameters.MinimumHorizontalDragDistance)
            { dragging = true; tile.Opacity = .55; }
        };
        tile.MouseLeftButtonUp += (_, e) =>
        {
            if (!pressed) return;
            e.Handled = true;
            Point end = e.GetPosition(canvas);
            bool reorder = dragging;
            pressed = false;
            tile.ReleaseMouseCapture();
            tile.Opacity = 1;
            tile.Background = Brushes.Transparent;
            if (!reorder) return;
            int columns = Math.Min(panel.Columns, panel.Items.Count);
            int col = Math.Clamp((int)Math.Floor((end.X + panel.Spacing / 2.0) / (panel.IconSize + panel.Spacing)), 0, columns - 1);
            int row = Math.Max(0, (int)Math.Floor((end.Y + panel.Spacing / 2.0) / (panel.IconSize + panel.Spacing)));
            int target = Math.Clamp(row * columns + col, 0, panel.Items.Count - 1);
            int from = panel.Items.IndexOf(item);
            if (from >= 0 && from != target)
            { panel.Items.RemoveAt(from); panel.Items.Insert(target, item); main.Refresh(panel); }
        };
        tile.LostMouseCapture += (_, _) => { pressed = false; dragging = false; tile.Opacity = 1; tile.Background = Brushes.Transparent; };
    }
    private void StartMove(object sender, MouseButtonEventArgs e)
    {
        if (e.Handled || e.ClickCount != 1) return;
        dragStart = PointToScreen(e.GetPosition(this));
        windowStart = new Point(Left, Top);
        moving = true;
        CaptureMouse();
    }
    private void MovePanel(object sender, MouseEventArgs e)
    {
        if (!moving) return;
        Point now = PointToScreen(e.GetPosition(this));
        var transform = PresentationSource.FromVisual(this)?.CompositionTarget?.TransformFromDevice ?? Matrix.Identity;
        Vector delta = transform.Transform(now - dragStart);
        Left = windowStart.X + delta.X;
        Top = windowStart.Y + delta.Y;
    }
    private void EndMove(object sender, MouseButtonEventArgs e)
    {
        if (!moving) return;
        moving = false;
        ReleaseMouseCapture();
        EnsureOnScreen();
        SavePosition();
    }
    private void SavePosition() { panel.X = Left; panel.Y = Top; main.Save(); }
    public void EnsureOnScreen()
    {
        if (!IsVisible || PresentationSource.FromVisual(this) == null) return;
        Point center = PointToScreen(new Point(Width / 2, Height / 2));
        var screen = System.Windows.Forms.Screen.FromPoint(new System.Drawing.Point((int)center.X, (int)center.Y));
        var area = screen.WorkingArea;
        Point tl = PointToScreen(new Point(0, 0));
        Point br = PointToScreen(new Point(Width, Height));
        double nx = Math.Clamp(tl.X, area.Left, Math.Max(area.Left, area.Right - (br.X - tl.X)));
        double ny = Math.Clamp(tl.Y, area.Top, Math.Max(area.Top, area.Bottom - (br.Y - tl.Y)));
        var transform = PresentationSource.FromVisual(this)?.CompositionTarget?.TransformFromDevice ?? Matrix.Identity;
        Vector delta = transform.Transform(new Vector(nx - tl.X, ny - tl.Y));
        Left += delta.X;
        Top += delta.Y;
        panel.X = Left;
        panel.Y = Top;
    }
}
