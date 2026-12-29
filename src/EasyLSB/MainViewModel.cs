using CommunityToolkit.Mvvm.ComponentModel;
using EasyLSB.Core;
using System.IO;
using System.Text;
using System.Windows.Media;
using System.Windows.Media.Imaging;

namespace EasyLSB;

public partial class MainViewModel : ObservableObject
{
    private Picture? picture;
    private string? sourcePath;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(Ready))]
    public partial bool Busy { get; set; }
    public bool Ready => !Busy;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(Hiding), nameof(Title), nameof(Subtitle))]
    public partial bool Reading { get; set; }
    public bool Hiding => !Reading;
    public string Title => Reading ? "提取文本" : "隐藏文本";
    public string Subtitle => Reading ? "选择 EasyLSB 生成的图片，自动提取并检查文本。" : "把一段文字藏进图片，另存为无损 PNG。";

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(HasPicture), nameof(Empty))]
    public partial BitmapSource? Preview { get; private set; }
    public bool HasPicture => Preview != null;
    public bool Empty => !HasPicture;

    [ObservableProperty] public partial string ImageInfo { get; private set; } = "";
    [ObservableProperty] public partial string Status { get; set; } = "";
    [ObservableProperty] public partial string Draft { get; set; } = "";
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(CanCopy))]
    public partial string Result { get; private set; } = "";
    public bool CanCopy => Result.Length > 0;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(CanSave), nameof(Meter), nameof(Usage))]
    public partial int Used { get; private set; }
    public int Capacity => picture?.Capacity ?? 0;
    public bool CanSave => Used > 0 && Used <= Capacity;
    public double Meter => Capacity == 0 ? 0 : Math.Min(1, (double)Used / Capacity);
    public string Usage => !HasPicture ? $"{Used:N0} 字节" :
        Used > Capacity ? $"超出 {Used - Capacity:N0} 字节" : $"{Used:N0} / {Capacity:N0} 字节";
    public string SuggestedName => (Path.GetFileNameWithoutExtension(sourcePath) ?? "图片") + "-EasyLSB.png";

    partial void OnDraftChanged(string value)
    {
        Used = Encoding.UTF8.GetByteCount(value);
        Status = "";
    }

    public async Task LoadAsync(Func<Picture> load, string? path)
    {
        Result = "";
        Status = "正在读取图片…";
        var (loaded, preview) = await Task.Run(() =>
        {
            var image = load();
            var bitmap = BitmapSource.Create(image.Width, image.Height, 96, 96, PixelFormats.Bgra32,
                null, image.CopyBgra(), image.Width * 4);
            bitmap.Freeze();
            return (image, bitmap);
        });
        picture = loaded;
        sourcePath = path;
        Preview = preview;
        ImageInfo = $"{Path.GetFileName(path) ?? "剪贴板"}   ·   {loaded.Width} × {loaded.Height}";
        OnPropertyChanged(nameof(CanSave));
        OnPropertyChanged(nameof(Meter));
        OnPropertyChanged(nameof(Usage));
        await ChangeModeAsync(Reading);
    }

    public async Task ChangeModeAsync(bool read)
    {
        Reading = read;
        Result = "";
        Status = "";
        if (picture is null) return;
        if (Capacity == 0) Status = "图片太小，请换一张大图。";
        else if (Reading)
        {
            Status = "正在提取文本…";
            var extraction = await Task.Run(picture.Extract);
            Result = extraction.Text;
            Status = extraction.CorrectedBytes == 0 ? "完整性校验通过" :
                $"已修复 {extraction.CorrectedBytes} 个字节，校验通过";
        }
    }

    public async Task SaveAsync(string path)
    {
        if (picture is null || !CanSave) return;
        if (string.Equals(path, sourcePath, StringComparison.OrdinalIgnoreCase))
            throw new ArgumentException("请选择其他文件名，避免覆盖原图。");
        if (!string.Equals(Path.GetExtension(path), ".png", StringComparison.OrdinalIgnoreCase))
            throw new ArgumentException("请使用 .png 扩展名。");

        Status = "正在保存…";
        string text = Draft;
        await Task.Run(() =>
        {
            string temp = Path.Combine(Path.GetDirectoryName(path)!, Path.GetRandomFileName());
            var stream = new FileStream(temp, FileMode.CreateNew, FileAccess.Write);
            try
            {
                using (stream) picture.SavePng(stream, text);
                File.Move(temp, path, overwrite: true);
            }
            catch
            {
                File.Delete(temp);
                throw;
            }
        });
        Status = $"已保存到 {path}";
    }
}
