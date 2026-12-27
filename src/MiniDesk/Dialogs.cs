using System;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Interop;
using System.Windows.Markup;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Shapes;
using Microsoft.Win32;
using Forms = System.Windows.Forms;

namespace MiniDesk;

public static class Dialogs
{
    private static readonly Lazy<ImageSource?> AppIcon = new(() =>
    {
        try
        {
            string? exe = Environment.ProcessPath;
            if (string.IsNullOrEmpty(exe)) return null;
            using var icon = System.Drawing.Icon.ExtractAssociatedIcon(exe);
            if (icon == null) return null;
            var src = Imaging.CreateBitmapSourceFromHIcon(icon.Handle, Int32Rect.Empty, BitmapSizeOptions.FromEmptyOptions());
            src.Freeze();
            return src;
        }
        catch { return null; }
    });

    private const string RoundedStylesXaml = """
        <ResourceDictionary xmlns="http://schemas.microsoft.com/winfx/2006/xaml/presentation"
                            xmlns:x="http://schemas.microsoft.com/winfx/2006/xaml">
            <Style TargetType="TextBox">
                <Setter Property="SnapsToDevicePixels" Value="True"/>
                <Setter Property="Background" Value="#252525"/>
                <Setter Property="Foreground" Value="#F0F0F0"/>
                <Setter Property="CaretBrush" Value="#F0F0F0"/>
                <Setter Property="BorderBrush" Value="#555555"/>
                <Setter Property="BorderThickness" Value="1"/>
                <Setter Property="VerticalContentAlignment" Value="Center"/>
                <Setter Property="Template">
                    <Setter.Value>
                        <ControlTemplate TargetType="TextBox">
                            <Border x:Name="Bd"
                                    Background="{TemplateBinding Background}"
                                    BorderBrush="{TemplateBinding BorderBrush}"
                                    BorderThickness="{TemplateBinding BorderThickness}"
                                    CornerRadius="8"
                                    SnapsToDevicePixels="True">
                                <ScrollViewer x:Name="PART_ContentHost"
                                              Margin="0"
                                              VerticalAlignment="{TemplateBinding VerticalContentAlignment}"/>
                            </Border>
                            <ControlTemplate.Triggers>
                                <Trigger Property="IsMouseOver" Value="True">
                                    <Setter TargetName="Bd" Property="BorderBrush" Value="#777777"/>
                                    <Setter TargetName="Bd" Property="Background" Value="#303030"/>
                                </Trigger>
                                <Trigger Property="IsKeyboardFocused" Value="True">
                                    <Setter TargetName="Bd" Property="BorderBrush" Value="#AAAAAA"/>
                                    <Setter TargetName="Bd" Property="Background" Value="#353535"/>
                                </Trigger>
                                <Trigger Property="IsEnabled" Value="False">
                                    <Setter TargetName="Bd" Property="Opacity" Value="0.6"/>
                                </Trigger>
                            </ControlTemplate.Triggers>
                        </ControlTemplate>
                    </Setter.Value>
                </Setter>
            </Style>
            <Style TargetType="Button">
                <Setter Property="SnapsToDevicePixels" Value="True"/>
                <Setter Property="Background" Value="#303030"/>
                <Setter Property="Foreground" Value="#F0F0F0"/>
                <Setter Property="BorderBrush" Value="#606060"/>
                <Setter Property="BorderThickness" Value="1"/>
                <Setter Property="Padding" Value="8,4,8,4"/>
                <Setter Property="Template">
                    <Setter.Value>
                        <ControlTemplate TargetType="Button">
                            <Border x:Name="Bd"
                                    Background="{TemplateBinding Background}"
                                    BorderBrush="{TemplateBinding BorderBrush}"
                                    BorderThickness="{TemplateBinding BorderThickness}"
                                    CornerRadius="8"
                                    Padding="{TemplateBinding Padding}"
                                    SnapsToDevicePixels="True">
                                <ContentPresenter HorizontalAlignment="Center"
                                                  VerticalAlignment="Center"
                                                  RecognizesAccessKey="True"/>
                            </Border>
                            <ControlTemplate.Triggers>
                                <Trigger Property="IsDefault" Value="True">
                                    <Setter TargetName="Bd" Property="BorderBrush" Value="#AAAAAA"/>
                                    <Setter TargetName="Bd" Property="Background" Value="#404040"/>
                                </Trigger>
                                <Trigger Property="IsMouseOver" Value="True">
                                    <Setter TargetName="Bd" Property="Background" Value="#444444"/>
                                    <Setter TargetName="Bd" Property="BorderBrush" Value="#888888"/>
                                </Trigger>
                                <Trigger Property="IsPressed" Value="True">
                                    <Setter TargetName="Bd" Property="Background" Value="#202020"/>
                                    <Setter TargetName="Bd" Property="BorderBrush" Value="#999999"/>
                                </Trigger>
                                <Trigger Property="IsEnabled" Value="False">
                                    <Setter TargetName="Bd" Property="Opacity" Value="0.55"/>
                                </Trigger>
                            </ControlTemplate.Triggers>
                        </ControlTemplate>
                    </Setter.Value>
                </Setter>
            </Style>
            <Style TargetType="CheckBox">
                <Setter Property="SnapsToDevicePixels" Value="True"/>
                <Setter Property="Foreground" Value="#F0F0F0"/>
                <Setter Property="VerticalContentAlignment" Value="Center"/>
                <Setter Property="Template">
                    <Setter.Value>
                        <ControlTemplate TargetType="CheckBox">
                            <StackPanel Orientation="Horizontal" VerticalAlignment="Center" Background="Transparent">
                                <Border x:Name="Box"
                                        Width="16" Height="16"
                                        CornerRadius="4"
                                        Background="#252525"
                                        BorderBrush="#666666"
                                        BorderThickness="1"
                                        VerticalAlignment="Center">
                                    <Path x:Name="CheckMark"
                                          Data="M 3,8 L 6.5,11.5 L 13,4.5"
                                          Stroke="#FFFFFF"
                                          StrokeThickness="2"
                                          StrokeStartLineCap="Round"
                                          StrokeEndLineCap="Round"
                                          StrokeLineJoin="Round"
                                          Visibility="Collapsed"/>
                                </Border>
                                <ContentPresenter Margin="6,0,0,0"
                                                  VerticalAlignment="Center"
                                                  RecognizesAccessKey="True"/>
                            </StackPanel>
                            <ControlTemplate.Triggers>
                                <Trigger Property="IsChecked" Value="True">
                                    <Setter TargetName="Box" Property="Background" Value="#888888"/>
                                    <Setter TargetName="Box" Property="BorderBrush" Value="#AAAAAA"/>
                                    <Setter TargetName="CheckMark" Property="Visibility" Value="Visible"/>
                                </Trigger>
                                <Trigger Property="IsMouseOver" Value="True">
                                    <Setter TargetName="Box" Property="BorderBrush" Value="#AAAAAA"/>
                                </Trigger>
                                <Trigger Property="IsEnabled" Value="False">
                                    <Setter TargetName="Box" Property="Opacity" Value="0.55"/>
                                </Trigger>
                            </ControlTemplate.Triggers>
                        </ControlTemplate>
                    </Setter.Value>
                </Setter>
            </Style>
            <Style TargetType="ComboBoxItem">
                <Setter Property="Background" Value="#252525"/>
                <Setter Property="Foreground" Value="#F0F0F0"/>
                <Setter Property="Padding" Value="8,5"/>
                <Setter Property="Template">
                    <Setter.Value>
                        <ControlTemplate TargetType="ComboBoxItem">
                            <Border x:Name="item" Background="{TemplateBinding Background}" Padding="{TemplateBinding Padding}">
                                <ContentPresenter/>
                            </Border>
                            <ControlTemplate.Triggers>
                                <Trigger Property="IsHighlighted" Value="True">
                                    <Setter TargetName="item" Property="Background" Value="#454545"/>
                                </Trigger>
                                <Trigger Property="IsSelected" Value="True">
                                    <Setter TargetName="item" Property="Background" Value="#383838"/>
                                </Trigger>
                            </ControlTemplate.Triggers>
                        </ControlTemplate>
                    </Setter.Value>
                </Setter>
            </Style>
            <Style TargetType="ComboBox">
                <Setter Property="Background" Value="#252525"/>
                <Setter Property="Foreground" Value="#F0F0F0"/>
                <Setter Property="MinHeight" Value="30"/>
                <Setter Property="Template">
                    <Setter.Value>
                        <ControlTemplate TargetType="ComboBox">
                            <Grid>
                                <ToggleButton Focusable="False" ClickMode="Press"
                                    IsChecked="{Binding IsDropDownOpen, Mode=TwoWay, RelativeSource={RelativeSource TemplatedParent}}">
                                    <ToggleButton.Template>
                                        <ControlTemplate TargetType="ToggleButton">
                                            <Border x:Name="toggle" CornerRadius="8" Background="#252525" BorderBrush="#555555" BorderThickness="1"/>
                                            <ControlTemplate.Triggers>
                                                <Trigger Property="IsMouseOver" Value="True">
                                                    <Setter TargetName="toggle" Property="BorderBrush" Value="#AAAAAA"/>
                                                </Trigger>
                                            </ControlTemplate.Triggers>
                                        </ControlTemplate>
                                    </ToggleButton.Template>
                                </ToggleButton>
                                <ContentPresenter Margin="9,0,28,0" VerticalAlignment="Center" IsHitTestVisible="False"
                                    Content="{TemplateBinding SelectionBoxItem}"
                                    ContentTemplate="{TemplateBinding SelectionBoxItemTemplate}"/>
                                <TextBlock Text="⌄" Foreground="#DDDDDD" HorizontalAlignment="Right"
                                    VerticalAlignment="Center" Margin="0,0,9,0" IsHitTestVisible="False"/>
                                <Popup x:Name="PART_Popup" Placement="Bottom" AllowsTransparency="True"
                                    IsOpen="{TemplateBinding IsDropDownOpen}" Focusable="False">
                                    <Border Background="#252525" BorderBrush="#555555" BorderThickness="1" CornerRadius="6"
                                        MinWidth="{Binding ActualWidth, RelativeSource={RelativeSource TemplatedParent}}">
                                        <ScrollViewer MaxHeight="240">
                                            <ItemsPresenter/>
                                        </ScrollViewer>
                                    </Border>
                                </Popup>
                            </Grid>
                        </ControlTemplate>
                    </Setter.Value>
                </Setter>
            </Style>
        </ResourceDictionary>
        """;

    private static (Window window, StackPanel body) Create(string title, double width = 360)
    {
        var window = new Window
        {
            Title = title, Width = width, SizeToContent = SizeToContent.Height,
            ResizeMode = ResizeMode.NoResize, WindowStartupLocation = WindowStartupLocation.CenterScreen,
            ShowInTaskbar = false,
            WindowStyle = WindowStyle.None,
            AllowsTransparency = true,
            Background = Brushes.Transparent,
            Foreground = new SolidColorBrush(Color.FromRgb(240, 240, 240))
        };
        if (XamlReader.Parse(RoundedStylesXaml) is ResourceDictionary styles)
            window.Resources.MergedDictionaries.Add(styles);
        var owner = Application.Current?.Windows.Cast<Window>().FirstOrDefault(w => w.IsActive && w.IsVisible);
        if (owner != null) { window.Owner = owner; window.WindowStartupLocation = WindowStartupLocation.CenterOwner; }

        var root = new StackPanel();
        var titleBar = new Grid
        {
            Height = 34,
            Background = Brushes.Transparent,
            Margin = new Thickness(12, 4, 8, 0)
        };
        titleBar.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
        titleBar.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
        titleBar.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
        titleBar.MouseLeftButtonDown += (_, e) => { if (e.ChangedButton == MouseButton.Left) window.DragMove(); };

        if (AppIcon.Value != null)
        {
            var iconImg = new Image
            {
                Source = AppIcon.Value,
                Width = 16,
                Height = 16,
                Margin = new Thickness(0, 0, 8, 0),
                VerticalAlignment = VerticalAlignment.Center
            };
            Grid.SetColumn(iconImg, 0);
            titleBar.Children.Add(iconImg);
        }

        var titleText = new TextBlock
        {
            Text = title,
            VerticalAlignment = VerticalAlignment.Center,
            FontSize = 13,
            Foreground = new SolidColorBrush(Color.FromRgb(240, 240, 240))
        };
        Grid.SetColumn(titleText, 1);
        titleBar.Children.Add(titleText);

        var closeBtn = new Button
        {
            Content = "✕",
            Width = 28,
            Height = 26,
            Padding = new Thickness(0),
            Background = Brushes.Transparent,
            BorderThickness = new Thickness(0),
            FontSize = 12,
            VerticalAlignment = VerticalAlignment.Center
        };
        closeBtn.Click += (_, _) => window.Close();
        Grid.SetColumn(closeBtn, 2);
        titleBar.Children.Add(closeBtn);

        var body = new StackPanel { Margin = new Thickness(18, 8, 18, 18) };
        root.Children.Add(titleBar);
        root.Children.Add(body);

        var decorated = new Grid();
        decorated.SizeChanged += (_, e) => decorated.Clip = new RectangleGeometry(new Rect(0, 0, e.NewSize.Width, e.NewSize.Height), 12, 12);
        decorated.Children.Add(SnowDecorLayer());
        decorated.Children.Add(root);
        window.Content = new Border
        {
            CornerRadius = new CornerRadius(12),
            BorderBrush = new SolidColorBrush(Color.FromRgb(100, 100, 100)),
            BorderThickness = new Thickness(1),
            Background = new LinearGradientBrush(
                new GradientStopCollection
                {
                    new(Color.FromRgb(30, 30, 30), 0.0),
                    new(Color.FromRgb(38, 38, 38), 0.5),
                    new(Color.FromRgb(20, 20, 20), 1.0)
                },
                new Point(0, 0),
                new Point(1, 1)),
            Child = decorated
        };
        return (window, body);
    }
    private static TextBox Field(StackPanel body, string label, string value)
    {
        body.Children.Add(new TextBlock { Text = label, Margin = new Thickness(0, 7, 0, 4) });
        var box = new TextBox { Text = value, Padding = new Thickness(5), MinHeight = 27 };
        body.Children.Add(box);
        return box;
    }
    private static void Buttons(Window window, StackPanel body, Action accept, string acceptText = "确定")
    {
        var row = new StackPanel { Orientation = Orientation.Horizontal, HorizontalAlignment = HorizontalAlignment.Right, Margin = new Thickness(0, 16, 0, 0) };
        var ok = new Button { Content = acceptText, MinWidth = 70, Padding = new Thickness(8, 4, 8, 4), IsDefault = true };
        ok.Click += (_, _) => accept();
        var cancel = new Button { Content = "取消", MinWidth = 70, Margin = new Thickness(8, 0, 0, 0), IsCancel = true };
        row.Children.Add(ok);
        row.Children.Add(cancel);
        body.Children.Add(row);
    }
    public static string? Text(string title, string label, string initial)
    {
        var (window, body) = Create(title);
        var box = Field(body, label, initial);
        string? result = null;
        Buttons(window, body, () =>
        {
            if (string.IsNullOrWhiteSpace(box.Text)) { MessageBox.Show(window, "请输入名称。"); return; }
            result = box.Text.Trim(); window.DialogResult = true;
        });
        window.Loaded += (_, _) => { box.Focus(); box.SelectAll(); };
        window.ShowDialog();
        return result;
    }
    public static Shortcut? AddShortcut()
    {
        var (window, body) = Create("添加工具", 410);
        body.Children.Add(new TextBlock { Text = "工具类型", Margin = new Thickness(0, 0, 0, 4) });
        var type = new ComboBox { ItemsSource = new[] { "程序", "文件", "文件夹", "网页" }, SelectedIndex = 0 };
        body.Children.Add(type);
        var target = Field(body, "路径或网址", "");
        var browse = new Button { Content = "浏览…", HorizontalAlignment = HorizontalAlignment.Right, Margin = new Thickness(0, 5, 0, 0), Padding = new Thickness(10, 3, 10, 3) };
        body.Children.Add(browse);
        var name = Field(body, "显示名称（可选）", "");
        type.SelectionChanged += (_, _) => { target.Text = ""; browse.IsEnabled = type.SelectedIndex != 3; };
        browse.Click += (_, _) =>
        {
            if (type.SelectedIndex == 2)
            {
                using var dialog = new Forms.FolderBrowserDialog();
                if (dialog.ShowDialog() == Forms.DialogResult.OK) target.Text = dialog.SelectedPath;
            }
            else
            {
                var dialog = new OpenFileDialog { Filter = type.SelectedIndex == 0 ? "程序 (*.exe)|*.exe|所有文件 (*.*)|*.*" : "所有文件 (*.*)|*.*" };
                if (dialog.ShowDialog(window) == true) target.Text = dialog.FileName;
            }
        };
        Shortcut? result = null;
        Buttons(window, body, () =>
        {
            var kind = (ShortcutType)type.SelectedIndex;
            string path = target.Text.Trim();
            if (!LaunchService.IsValid(kind, path)) { MessageBox.Show(window, "请选择有效的路径或 HTTP/HTTPS 网址。"); return; }
            string display = name.Text.Trim();
            if (display.Length == 0)
                display = kind == ShortcutType.Web ? new Uri(path).Host : kind == ShortcutType.Folder ? new DirectoryInfo(path).Name : System.IO.Path.GetFileNameWithoutExtension(path);
            result = new Shortcut { Name = display, Target = path, Type = kind };
            window.DialogResult = true;
        });
        window.ShowDialog();
        return result;
    }
    public static string? IconFile()
    {
        var dialog = new OpenFileDialog { Title = "选择图标", Filter = "图像文件|*.png;*.ico;*.jpg;*.jpeg;*.bmp|所有文件|*.*" };
        return dialog.ShowDialog() == true ? dialog.FileName : null;
    }
    private static T ParseTemplate<T>(string xaml) => (T)XamlReader.Parse(xaml);

    private static Brush BrushFrom(string hex) => (Brush)new BrushConverter().ConvertFromString(hex)!;

    private static LinearGradientBrush GradientFrom(string startHex, string midHex, string endHex) =>
        new(new GradientStopCollection
        {
            new GradientStop((Color)ColorConverter.ConvertFromString(startHex)!, 0.0),
            new GradientStop((Color)ColorConverter.ConvertFromString(midHex)!, 0.55),
            new GradientStop((Color)ColorConverter.ConvertFromString(endHex)!, 1.0)
        }, new Point(0, 0), new Point(1, 1));

    private static ControlTemplate SnowTextBoxTemplate() => ParseTemplate<ControlTemplate>(@"
        <ControlTemplate xmlns='http://schemas.microsoft.com/winfx/2006/xaml/presentation'
                         xmlns:x='http://schemas.microsoft.com/winfx/2006/xaml'
                         TargetType='TextBox'>
            <Border x:Name='border' CornerRadius='8' Background='{TemplateBinding Background}'
                    BorderBrush='{TemplateBinding BorderBrush}' BorderThickness='{TemplateBinding BorderThickness}'
                    SnapsToDevicePixels='True'>
                <ScrollViewer x:Name='PART_ContentHost' Focusable='False'
                              VerticalAlignment='{TemplateBinding VerticalContentAlignment}'
                              HorizontalScrollBarVisibility='Hidden' VerticalScrollBarVisibility='Hidden'/>
            </Border>
            <ControlTemplate.Triggers>
                <Trigger Property='IsMouseOver' Value='True'>
                    <Setter TargetName='border' Property='BorderBrush' Value='#9C9C9C'/>
                </Trigger>
                <Trigger Property='IsKeyboardFocused' Value='True'>
                    <Setter TargetName='border' Property='BorderBrush' Value='#BEBEBE'/>
                    <Setter TargetName='border' Property='Background' Value='#2D2D2D'/>
                </Trigger>
            </ControlTemplate.Triggers>
        </ControlTemplate>");

    private static ControlTemplate SnowButtonTemplate(Brush hoverBrush, Brush pressedBrush, double radius = 8)
    {
        var template = ParseTemplate<ControlTemplate>($@"
        <ControlTemplate xmlns='http://schemas.microsoft.com/winfx/2006/xaml/presentation'
                         xmlns:x='http://schemas.microsoft.com/winfx/2006/xaml'
                         TargetType='Button'>
            <Border x:Name='border' CornerRadius='{radius}' Background='{{TemplateBinding Background}}'
                    BorderBrush='{{TemplateBinding BorderBrush}}' BorderThickness='{{TemplateBinding BorderThickness}}'
                    Padding='{{TemplateBinding Padding}}' SnapsToDevicePixels='True'>
                <ContentPresenter HorizontalAlignment='Center' VerticalAlignment='Center' RecognizesAccessKey='True'/>
            </Border>
        </ControlTemplate>");
        var hover = new Trigger { Property = UIElement.IsMouseOverProperty, Value = true };
        hover.Setters.Add(new Setter(Border.BackgroundProperty, hoverBrush, "border"));
        var pressed = new Trigger { Property = System.Windows.Controls.Primitives.ButtonBase.IsPressedProperty, Value = true };
        pressed.Setters.Add(new Setter(Border.BackgroundProperty, pressedBrush, "border"));
        template.Triggers.Add(hover);
        template.Triggers.Add(pressed);
        return template;
    }

    private static ControlTemplate SnowCheckBoxTemplate() => ParseTemplate<ControlTemplate>(@"
        <ControlTemplate xmlns='http://schemas.microsoft.com/winfx/2006/xaml/presentation'
                         xmlns:x='http://schemas.microsoft.com/winfx/2006/xaml'
                         TargetType='CheckBox'>
            <StackPanel Orientation='Horizontal' Background='Transparent' Cursor='Hand'>
                <Border x:Name='box' Width='18' Height='18' CornerRadius='5'
                        Background='#242424' BorderBrush='#5C5C5C' BorderThickness='1.2'
                        VerticalAlignment='Center'>
                    <Path x:Name='check' Visibility='Collapsed' Stroke='#181818' StrokeThickness='2'
                          StrokeStartLineCap='Round' StrokeEndLineCap='Round' StrokeLineJoin='Round'
                          Data='M 3.5,8.5 L 7,12 L 13.5,4.5' SnapsToDevicePixels='True'/>
                </Border>
                <ContentPresenter Margin='8,0,0,0' VerticalAlignment='Center'/>
            </StackPanel>
            <ControlTemplate.Triggers>
                <Trigger Property='IsChecked' Value='True'>
                    <Setter TargetName='box' Property='Background' Value='#EAEAEA'/>
                    <Setter TargetName='box' Property='BorderBrush' Value='#C4C4C4'/>
                    <Setter TargetName='check' Property='Visibility' Value='Visible'/>
                </Trigger>
                <Trigger Property='IsMouseOver' Value='True'>
                    <Setter TargetName='box' Property='BorderBrush' Value='#C4C4C4'/>
                </Trigger>
            </ControlTemplate.Triggers>
        </ControlTemplate>");

    internal static System.Windows.Shapes.Path SnowflakeShape(double size, double opacity)
    {
        var g = new GeometryGroup();
        double r = size / 2;
        for (int i = 0; i < 6; i++)
        {
            double a = i * Math.PI / 3;
            double cos = Math.Cos(a), sin = Math.Sin(a);
            g.Children.Add(new LineGeometry(new Point(r, r), new Point(r + r * cos, r + r * sin)));
            double bx = r + r * 0.58 * cos, by = r + r * 0.58 * sin;
            double bLen = r * 0.28;
            g.Children.Add(new LineGeometry(new Point(bx, by), new Point(bx + bLen * Math.Cos(a + 0.65), by + bLen * Math.Sin(a + 0.65))));
            g.Children.Add(new LineGeometry(new Point(bx, by), new Point(bx + bLen * Math.Cos(a - 0.65), by + bLen * Math.Sin(a - 0.65))));
        }
        return new System.Windows.Shapes.Path
        {
            Data = g,
            Width = size,
            Height = size,
            Stroke = new SolidColorBrush(Color.FromArgb((byte)Math.Round(opacity * 255), 255, 255, 255)),
            StrokeThickness = 1.2,
            StrokeStartLineCap = PenLineCap.Round,
            StrokeEndLineCap = PenLineCap.Round,
            IsHitTestVisible = false
        };
    }

    private static Grid SnowDecorLayer()
    {
        var layer = new Grid { IsHitTestVisible = false };

        var flakeTop = SnowflakeShape(30, 0.24);
        flakeTop.HorizontalAlignment = HorizontalAlignment.Right;
        flakeTop.VerticalAlignment = VerticalAlignment.Top;
        flakeTop.Margin = new Thickness(0, 8, 52, 0);
        layer.Children.Add(flakeTop);

        var flakeMid = SnowflakeShape(19, 0.16);
        flakeMid.HorizontalAlignment = HorizontalAlignment.Right;
        flakeMid.VerticalAlignment = VerticalAlignment.Top;
        flakeMid.Margin = new Thickness(0, 52, 17, 0);
        layer.Children.Add(flakeMid);

        var flakeBottom = SnowflakeShape(30, 0.14);
        flakeBottom.HorizontalAlignment = HorizontalAlignment.Left;
        flakeBottom.VerticalAlignment = VerticalAlignment.Bottom;
        flakeBottom.Margin = new Thickness(-10, 0, 0, 18);
        layer.Children.Add(flakeBottom);

        foreach (var (x, y, sz, op) in new[] { (38.0, 26.0, 2.5, 0.35), (140.0, 22.0, 2.0, 0.28), (240.0, 32.0, 3.0, 0.32), (305.0, 96.0, 2.2, 0.25), (26.0, 220.0, 2.4, 0.22) })
        {
            layer.Children.Add(new Ellipse
            {
                Width = sz,
                Height = sz,
                HorizontalAlignment = HorizontalAlignment.Left,
                VerticalAlignment = VerticalAlignment.Top,
                Margin = new Thickness(x, y, 0, 0),
                Fill = new SolidColorBrush(Color.FromArgb((byte)Math.Round(op * 255), 255, 255, 255))
            });
        }

        return layer;
    }

    private static TextBox SnowField(StackPanel body, string label, string value, ControlTemplate template)
    {
        body.Children.Add(new TextBlock
        {
            Text = label,
            Foreground = BrushFrom("#C5C5C5"),
            FontSize = 12,
            FontWeight = FontWeights.Medium,
            Margin = new Thickness(0, 10, 0, 5)
        });
        var box = new TextBox
        {
            Text = value,
            Padding = new Thickness(10, 6, 10, 6),
            MinHeight = 32,
            FontSize = 13,
            Foreground = BrushFrom("#FAFAFA"),
            CaretBrush = BrushFrom("#BEBEBE"),
            SelectionBrush = BrushFrom("#7B7B7B"),
            Background = new SolidColorBrush(Color.FromArgb(225, 36, 36, 36)),
            BorderBrush = BrushFrom("#424242"),
            BorderThickness = new Thickness(1),
            VerticalContentAlignment = VerticalAlignment.Center,
            Template = template
        };
        body.Children.Add(box);
        return box;
    }

    private static Button SnowButton(string text, bool primary) => new()
    {
        Content = text,
        MinWidth = 76,
        Padding = new Thickness(14, 7, 14, 7),
        FontSize = 13,
        FontWeight = primary ? FontWeights.SemiBold : FontWeights.Normal,
        Foreground = BrushFrom(primary ? "#151515" : "#D0D0D0"),
        Background = primary ? BrushFrom("#F2F2F2") : new SolidColorBrush(Color.FromArgb(220, 38, 38, 38)),
        BorderBrush = BrushFrom(primary ? "#FFFFFF" : "#555555"),
        BorderThickness = new Thickness(1),
        Cursor = Cursors.Hand,
        Template = primary
            ? SnowButtonTemplate(BrushFrom("#DADADA"), BrushFrom("#BEBEBE"))
            : SnowButtonTemplate(BrushFrom("#383838"), BrushFrom("#1D1D1D"))
    };

    public static bool PanelSettings(PanelConfig panel)
    {
        var window = new Window
        {
            Title = "面板设置",
            Icon = AppIcon.Value,
            Width = 376,
            SizeToContent = SizeToContent.Height,
            ResizeMode = ResizeMode.NoResize,
            WindowStyle = WindowStyle.None,
            AllowsTransparency = true,
            Background = Brushes.Transparent,
            WindowStartupLocation = WindowStartupLocation.CenterScreen,
            ShowInTaskbar = false
        };
        var owner = Application.Current?.Windows.Cast<Window>().FirstOrDefault(w => w.IsActive && w.IsVisible);
        if (owner != null) { window.Owner = owner; window.WindowStartupLocation = WindowStartupLocation.CenterOwner; }

        var root = new Grid();
        foreach (int inset in new[] { 4, 6 })
        {
            root.Children.Add(new Border
            {
                Margin = new Thickness(inset, inset + 2, inset, inset - 2),
                CornerRadius = new CornerRadius(18 - (inset - 4)),
                Background = new SolidColorBrush(Color.FromArgb((byte)(inset == 4 ? 18 : 34), 0, 0, 0)),
                IsHitTestVisible = false
            });
        }

        var card = new Border
        {
            Margin = new Thickness(8),
            CornerRadius = new CornerRadius(16),
            Background = GradientFrom("#181818", "#1F1F1F", "#141414"),
            BorderBrush = new SolidColorBrush(Color.FromArgb(145, 210, 210, 210)),
            BorderThickness = new Thickness(1.2)
        };
        root.Children.Add(card);

        var inner = new Grid();
        inner.SizeChanged += (_, e) => inner.Clip = new RectangleGeometry(new Rect(0, 0, e.NewSize.Width, e.NewSize.Height), 15, 15);
        inner.Children.Add(SnowDecorLayer());

        var body = new StackPanel { Margin = new Thickness(20, 20, 20, 20) };
        inner.Children.Add(body);
        card.Child = inner;

        var header = new DockPanel { Margin = new Thickness(0, 0, 0, 6), Background = Brushes.Transparent };
        header.MouseLeftButtonDown += (_, e) => { if (e.ButtonState == MouseButtonState.Pressed) window.DragMove(); };

        var close = new Button
        {
            Content = "✕",
            Width = 28,
            Height = 28,
            FontSize = 12,
            Foreground = BrushFrom("#D4D4D4"),
            Background = Brushes.Transparent,
            BorderThickness = new Thickness(0),
            Cursor = Cursors.Hand,
            IsCancel = true,
            Template = SnowButtonTemplate(new SolidColorBrush(Color.FromArgb(140, 63, 63, 63)), new SolidColorBrush(Color.FromArgb(180, 40, 40, 40)), 8)
        };
        DockPanel.SetDock(close, Dock.Right);
        header.Children.Add(close);

        var titleRow = new StackPanel { Orientation = Orientation.Horizontal, VerticalAlignment = VerticalAlignment.Center };
        if (AppIcon.Value != null)
        {
            titleRow.Children.Add(new Image
            {
                Source = AppIcon.Value,
                Width = 18,
                Height = 18,
                Margin = new Thickness(0, 0, 8, 0),
                SnapsToDevicePixels = true
            });
        }
        titleRow.Children.Add(new TextBlock
        {
            Text = "面板设置",
            FontSize = 15,
            FontWeight = FontWeights.SemiBold,
            Foreground = BrushFrom("#FAFAFA"),
            VerticalAlignment = VerticalAlignment.Center
        });
        header.Children.Add(titleRow);
        body.Children.Add(header);

        var boxTemplate = SnowTextBoxTemplate();
        var name = SnowField(body, "面板名称", panel.Name, boxTemplate);
        var opacity = SnowField(body, "背景不透明度（15–90%）", Math.Round(panel.Opacity * 100).ToString(CultureInfo.InvariantCulture), boxTemplate);
        var size = SnowField(body, "图标大小（24–64 DIP）", panel.IconSize.ToString(), boxTemplate);
        var spacing = SnowField(body, "图标间距（0–20 DIP）", panel.Spacing.ToString(), boxTemplate);
        var columns = SnowField(body, "每行图标数（1–10）", panel.Columns.ToString(), boxTemplate);

        var top = new CheckBox
        {
            Content = "始终置顶",
            IsChecked = panel.Topmost,
            Foreground = BrushFrom("#E7E7E7"),
            FontSize = 13,
            Margin = new Thickness(0, 14, 0, 0),
            Template = SnowCheckBoxTemplate()
        };
        body.Children.Add(top);

        var footer = new DockPanel { Margin = new Thickness(0, 18, 0, 0) };
        var reset = SnowButton("恢复默认外观", false);
        reset.HorizontalAlignment = HorizontalAlignment.Left;
        reset.Click += (_, _) => { opacity.Text = "30"; size.Text = "36"; spacing.Text = "6"; columns.Text = "5"; top.IsChecked = true; };
        DockPanel.SetDock(reset, Dock.Left);
        footer.Children.Add(reset);

        bool changed = false;
        var actions = new StackPanel { Orientation = Orientation.Horizontal, HorizontalAlignment = HorizontalAlignment.Right };
        var ok = SnowButton("确定", true);
        ok.IsDefault = true;
        ok.Click += (_, _) =>
        {
            if (string.IsNullOrWhiteSpace(name.Text) ||
                !int.TryParse(opacity.Text, out int op) || op < 15 || op > 90 ||
                !int.TryParse(size.Text, out int sz) || sz < 24 || sz > 64 ||
                !int.TryParse(spacing.Text, out int sp) || sp < 0 || sp > 20 ||
                !int.TryParse(columns.Text, out int col) || col < 1 || col > 10)
            { MessageBox.Show(window, "请输入名称，并检查各项数值范围。"); return; }
            panel.Name = name.Text.Trim(); panel.Opacity = op / 100.0; panel.IconSize = sz;
            panel.Spacing = sp; panel.Columns = col; panel.Topmost = top.IsChecked == true;
            changed = true; window.DialogResult = true;
        };
        var cancel = SnowButton("取消", false);
        cancel.Margin = new Thickness(8, 0, 0, 0);
        cancel.IsCancel = true;
        actions.Children.Add(ok);
        actions.Children.Add(cancel);
        footer.Children.Add(actions);
        body.Children.Add(footer);

        window.Content = root;
        window.ShowDialog();
        return changed;
    }
}
