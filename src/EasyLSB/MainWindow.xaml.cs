using EasyLSB.Core;
using Microsoft.Win32;
using System.IO;
using System.Windows;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using Wpf.Ui.Appearance;
using Wpf.Ui.Controls;

namespace EasyLSB;

public partial class MainWindow : FluentWindow
{
    private readonly MainViewModel model = new();
    private readonly string preference = Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "EasyLSB", "theme.txt");
    private bool dark;

    public MainWindow()
    {
        InitializeComponent();
        DataContext = model;
    }

    private void OnLoaded(object sender, RoutedEventArgs e)
    {
        dark = ApplicationThemeManager.GetSystemTheme() == SystemTheme.Dark;
        try
        {
            if (File.Exists(preference) && bool.TryParse(File.ReadAllText(preference), out var saved))
                dark = saved;
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            model.Status = "无法读取主题设置，已跟随系统。";
        }
        ApplyTheme();
    }

    private void ApplyTheme()
    {
        var backdrop = OperatingSystem.IsWindowsVersionAtLeast(10, 0, 22000)
            ? WindowBackdropType.Mica : WindowBackdropType.None;
        ApplicationThemeManager.Apply(dark ? ApplicationTheme.Dark : ApplicationTheme.Light, backdrop);
        ThemeButton.Content = dark ? "浅色模式" : "深色模式";
        ThemeButton.Icon = new SymbolIcon(dark ? SymbolRegular.WeatherSunny24 : SymbolRegular.WeatherMoon24);
    }

    private void ToggleTheme(object sender, RoutedEventArgs e)
    {
        dark = !dark;
        ApplyTheme();
        try
        {
            Directory.CreateDirectory(Path.GetDirectoryName(preference)!);
            File.WriteAllText(preference, dark.ToString());
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            model.Status = "主题已切换，但未能保存偏好。";
        }
    }

    private async Task Run(Func<Task> action)
    {
        if (model.Busy) return;
        model.Busy = true;
        try { await action(); }
        catch (Exception ex)
        {
            model.Status = ex switch
            {
                InvalidDataException or ArgumentException => ex.Message,
                UnauthorizedAccessException => "无法访问该文件，请检查权限或更换目录。",
                IOException => "无法读写文件，请检查文件是否完整、是否被占用。",
                _ => "操作失败，请确认图片格式和文件内容是否有效。"
            };
        }
        finally { model.Busy = false; }
    }

    private async void HidePage(object sender, RoutedEventArgs e) => await Run(() => model.ChangeModeAsync(false));
    private async void ReadPage(object sender, RoutedEventArgs e) => await Run(() => model.ChangeModeAsync(true));

    private Task Open(string path) => Run(() => model.LoadAsync(() =>
    {
        using var stream = File.OpenRead(path);
        return Picture.Load(stream);
    }, path));

    private async void Browse(object sender, RoutedEventArgs e)
    {
        var dialog = new OpenFileDialog
        {
            Title = "选择图片",
            Filter = "图片文件|*.png;*.jpg;*.jpeg;*.jpe;*.bmp;*.webp;*.tif;*.tiff"
        };
        if (dialog.ShowDialog(this) == true) await Open(dialog.FileName);
    }

    private void OnDragOver(object sender, DragEventArgs e)
    {
        if (!e.Data.GetDataPresent(DataFormats.FileDrop)) return;
        e.Effects = model.Ready ? DragDropEffects.Copy : DragDropEffects.None;
        e.Handled = true;
    }

    private async void OnDrop(object sender, DragEventArgs e)
    {
        if (e.Data.GetData(DataFormats.FileDrop) is not string[] paths) return;
        e.Handled = true;
        if (paths.Length == 1) await Open(paths[0]);
        else model.Status = "请每次拖入一张图片。";
    }

    private async void OnKeyDown(object sender, KeyEventArgs e)
    {
        if (Keyboard.Modifiers != ModifierKeys.Control || !model.Ready) return;
        if (e.Key == Key.O)
        {
            e.Handled = true;
            Browse(sender, e);
        }
        if (e.Key != Key.V) return;
        try
        {
            if (Clipboard.ContainsFileDropList() && Clipboard.GetFileDropList() is { Count: 1 } files)
            {
                e.Handled = true;
                await Open(files[0]!);
            }
            else if (Clipboard.ContainsImage())
            {
                e.Handled = true;
                var bitmap = new FormatConvertedBitmap(Clipboard.GetImage(), PixelFormats.Bgra32, null, 0);
                int width = bitmap.PixelWidth, height = bitmap.PixelHeight;
                Picture.CheckSize(width, height);
                var pixels = new byte[checked(width * height * 4)];
                bitmap.CopyPixels(pixels, width * 4, 0);
                await Run(() => model.LoadAsync(() => new Picture(width, height, pixels), null));
            }
        }
        catch (Exception) { model.Status = "无法粘贴图片，请直接打开原图。"; }
    }

    private async void Save(object sender, RoutedEventArgs e)
    {
        var dialog = new SaveFileDialog
        {
            Title = "另存为 PNG", DefaultExt = ".png", Filter = "PNG 图片|*.png", FileName = model.SuggestedName
        };
        if (dialog.ShowDialog(this) == true) await Run(() => model.SaveAsync(dialog.FileName));
    }

    private void Copy(object sender, RoutedEventArgs e)
    {
        try
        {
            Clipboard.SetText(model.Result);
            model.Status = "已复制到剪贴板";
        }
        catch (System.Runtime.InteropServices.ExternalException) { model.Status = "剪贴板正忙，请重试。"; }
    }

    private void About(object sender, RoutedEventArgs e) =>
        System.Windows.MessageBox.Show(this,
            "EasyLSB  0.1.0\n\n将 UTF-8 明文写入图片，自动校验和纠错。内容没有加密。\n\n" +
            "支持 PNG、JPEG、BMP、WebP 和 TIFF。动画或多页图片仅取第一帧。\n" +
            "分享时请发送原始 PNG 文件，压缩或缩放可能损坏文字。",
            "关于 EasyLSB", System.Windows.MessageBoxButton.OK, MessageBoxImage.Information);
}
