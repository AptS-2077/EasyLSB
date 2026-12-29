using System.Text;
using EasyLSB.Core;
using ImageMagick;

namespace EasyLSB.Tests;

public class PictureTests
{
    private const string Message = "中文 123 Hello 🌙\r\n第二行\n ";

    private static Picture SaveAndReload(Picture source, string text)
    {
        using var stream = new MemoryStream();
        source.SavePng(stream, text);
        Assert.Equal("PNG", Encoding.ASCII.GetString(stream.GetBuffer(), 1, 3));
        stream.Position = 0;
        return Picture.Load(stream);
    }

    [Theory]
    [InlineData(MagickFormat.Png)]
    [InlineData(MagickFormat.Jpeg)]
    [InlineData(MagickFormat.Bmp)]
    [InlineData(MagickFormat.Tiff)]
    [InlineData(MagickFormat.WebP)]
    [InlineData(MagickFormat.WebP, true)]
    public void SupportedInputsExportPng(MagickFormat format, bool lossless = false)
    {
        using var image = new MagickImage(MagickColors.Orange, 65, 61);
        if (lossless) image.Settings.SetDefine(MagickFormat.WebP, "lossless", true);
        using var input = new MemoryStream(image.ToByteArray(format));
        var picture = Picture.Load(input);
        Assert.Equal(new Extraction(Message, 0), SaveAndReload(picture, Message).Extract());
    }

    [Theory]
    [InlineData(MagickFormat.Gif)]
    [InlineData(MagickFormat.Ico)]
    public void UnsupportedInputsRejected(MagickFormat format)
    {
        using var image = new MagickImage(MagickColors.White, 32, 32);
        using var input = new MemoryStream(image.ToByteArray(format));
        Assert.Throws<InvalidDataException>(() => Picture.Load(input));
    }

    [Fact]
    public void PreservesAlphaAndUpperBitsAndStoresPlainUtf8()
    {
        var pixels = new byte[64 * 64 * 4];
        new Random(12).NextBytes(pixels);
        pixels[3] = 0;
        var original = new Picture(64, 64, pixels);
        byte[] saved = SaveAndReload(original, Message).CopyBgra();
        Assert.Equal(pixels, original.CopyBgra());
        for (int i = 0; i < pixels.Length; i++)
            Assert.InRange(pixels[i] ^ saved[i], 0, i % 4 == 3 ? 0 : 1);

        int bit = 0;
        foreach (byte value in Encoding.UTF8.GetBytes(Message + "\0"))
            for (int shift = 7; shift >= 0; shift--, bit++)
                Assert.Equal((value >> shift) & 1, saved[bit / 3 * 4 + 2 - bit % 3] & 1);
    }

    [Theory]
    [InlineData(222)]
    [InlineData(223)]
    [InlineData(445)]
    [InlineData(446)]
    [InlineData(1000)]
    public void BlockBoundaries(int length)
    {
        var text = new string('X', length);
        var picture = new Picture(73, 61, new byte[73 * 61 * 4]);
        Assert.Equal(text, SaveAndReload(picture, text).Extract().Text);
    }

    [Fact]
    public void EnforcesCapacityInBytes()
    {
        var picture = new Picture(32, 32, new byte[4096]);
        Assert.Equal(275, picture.Capacity);
        var text = new string('字', 91) + "ok";
        Assert.Equal(text, SaveAndReload(picture, text).Extract().Text);
        Assert.Throws<ArgumentException>(() => picture.SavePng(Stream.Null, text + "a"));
        Assert.Throws<ArgumentException>(() => picture.SavePng(Stream.Null, "bad\0text"));
        Assert.Throws<ArgumentException>(() => picture.SavePng(Stream.Null, ""));
        Assert.Throws<InvalidDataException>(() => picture.Extract());
        Assert.Equal(0, new Picture(1, 1, new byte[4]).Capacity);
    }

    private static void FlipByte(byte[] pixels, int position)
    {
        int bit = position * 8;
        pixels[bit / 3 * 4 + 2 - bit % 3] ^= 1;
    }

    [Fact]
    public void RepairsSixteenErrorsPerBlockAndDamagedFooter()
    {
        var source = new Picture(64, 64, new byte[16384]);
        string text = new string('好', 96);
        var pixels = SaveAndReload(source, text).CopyBgra();
        for (int i = 0; i < 16; i++)
        {
            FlipByte(pixels, i);
            FlipByte(pixels, 288 - i); // includes terminator
            FlipByte(pixels, 1536 - 44 + i);
        }
        Assert.Equal(new Extraction(text, 48), new Picture(64, 64, pixels).Extract());
        FlipByte(pixels, 16);
        Assert.Throws<InvalidDataException>(() => new Picture(64, 64, pixels).Extract());
    }

    [Fact]
    public void RejectsWrongCrcEvenWithValidParity()
    {
        var picture = new Picture(64, 64, new byte[16384]);
        var pixels = SaveAndReload(picture, "first").CopyBgra();
        var other = SaveAndReload(picture, "other").CopyBgra();
        // Swap in a valid footer for a different message with the same length.
        other.AsSpan(8192).CopyTo(pixels.AsSpan(8192));
        var error = Assert.Throws<InvalidDataException>(() => new Picture(64, 64, pixels).Extract());
        Assert.Contains("完整性", error.Message);
    }

    [Fact]
    public void MultipageTiffUsesOnlyFirstPage()
    {
        using var pages = new MagickImageCollection
        {
            new MagickImage(MagickColors.Red, 32, 32),
            new MagickImage(MagickColors.Blue, 48, 48)
        };
        using var input = new MemoryStream(pages.ToByteArray(MagickFormat.Tiff));
        var picture = Picture.Load(input);
        Assert.Equal(32, picture.Width);
        Assert.Equal(255, picture.CopyBgra()[2]);
        Assert.Equal(Message, SaveAndReload(picture, Message).Extract().Text);
    }

    [Fact]
    public void CorruptedPngPixelsCanBeRecoveredAfterResaving()
    {
        var original = new Picture(64, 64, new byte[16384]);
        byte[] pixels = SaveAndReload(original, Message).CopyBgra();
        FlipByte(pixels, 0);
        FlipByte(pixels, 5);
        using var image = new MagickImage();
        image.ReadPixels(pixels, new PixelReadSettings(64, 64, StorageType.Char, PixelMapping.BGRA));
        using var stream = new MemoryStream(image.ToByteArray(MagickFormat.Png32));
        Assert.Equal(new Extraction(Message, 2), Picture.Load(stream).Extract());
    }
}
