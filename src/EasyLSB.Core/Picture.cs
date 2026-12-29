using ImageMagick;

namespace EasyLSB.Core;

public sealed class Picture
{
    private readonly byte[] pixels;
    public int Width { get; }
    public int Height { get; }
    public int Capacity => TextCodec.Capacity(pixels.Length / 4);
    public byte[] CopyBgra() => (byte[])pixels.Clone();

    public Picture(int width, int height, ReadOnlySpan<byte> bgra)
    {
        CheckSize(width, height);
        if (bgra.Length != width * height * 4)
            throw new ArgumentException("像素数据长度不正确。");
        Width = width;
        Height = height;
        pixels = bgra.ToArray();
    }

    private Picture(MagickImage image)
    {
        image.AutoOrient();
        Width = checked((int)image.Width);
        Height = checked((int)image.Height);
        CheckSize(Width, Height);
        if (image.ColorSpace != ColorSpace.sRGB)
            image.ColorSpace = ColorSpace.sRGB;
        using var data = image.GetPixels();
        pixels = data.ToByteArray(PixelMapping.BGRA) ?? throw new InvalidDataException("无法读取像素。");
    }

    public static void CheckSize(long width, long height)
    {
        if (width <= 0 || height <= 0 || width > 32768 || height > 32768 || width * height > 40_000_000)
            throw new InvalidDataException("图片尺寸超出限制，单边最多 32768 像素，总计最多 4000 万像素。");
    }

    public static Picture Load(Stream input)
    {
        Span<byte> header = stackalloc byte[12];
        input.ReadExactly(header);
        var settings = new MagickReadSettings { Format = Detect(header), FrameCount = 1 };
        input.Position = 0;
        var info = new MagickImageInfo(input, settings);
        CheckSize(info.Width, info.Height);
        input.Position = 0;
        using var image = new MagickImage(input, settings);
        return new Picture(image);
    }

    private static MagickFormat Detect(ReadOnlySpan<byte> header)
    {
        if (header[0] == 0x89 && header[1..].StartsWith("PNG\r\n\u001a\n"u8)) return MagickFormat.Png;
        if (header[0] == 0xff && header[1] == 0xd8 && header[2] == 0xff) return MagickFormat.Jpeg;
        if (header.StartsWith("BM"u8)) return MagickFormat.Bmp;
        if (header.StartsWith("RIFF"u8) && header[8..].SequenceEqual("WEBP"u8)) return MagickFormat.WebP;
        if (header.StartsWith("II*\0"u8) || header.StartsWith("MM\0*"u8) ||
            header.StartsWith("II+\0"u8) || header.StartsWith("MM\0+"u8)) return MagickFormat.Tiff;
        throw new InvalidDataException("请选择 PNG、JPEG、BMP、WebP 或 TIFF 图片。");
    }

    public Extraction Extract() => TextCodec.Read(pixels);

    public void SavePng(Stream output, string text)
    {
        byte[] copy = CopyBgra();
        TextCodec.Write(copy, text);
        using var result = new MagickImage();
        result.ReadPixels(copy, new PixelReadSettings((uint)Width, (uint)Height, StorageType.Char, PixelMapping.BGRA));
        result.Write(output, MagickFormat.Png32);
    }
}
