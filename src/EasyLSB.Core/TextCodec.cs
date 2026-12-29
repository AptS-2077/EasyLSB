using System.Buffers.Binary;
using System.IO.Hashing;
using System.Text;
using ZXing.Common.ReedSolomon;

namespace EasyLSB.Core;

public record Extraction(string Text, int CorrectedBytes);

/// <summary>EasyLSB v1. Pixels are stored in BGRA order, traversed in RGB order.</summary>
internal static class TextCodec
{
    private const int Data = 223;
    private const int Parity = 32;
    private const int FooterSize = 12 + Parity;
    private static readonly UTF8Encoding Utf8 = new(false, true);

    public static int Capacity(int pixels)
    {
        int available = Math.Max(0, pixels * 3 / 8 - FooterSize);
        int full = Math.DivRem(available, Data + Parity, out int rest);
        return Math.Max(0, full * Data + Math.Max(0, rest - Parity) - 1);
    }

    public static void Write(byte[] bgra, string text)
    {
        if (text.Length == 0 || text.Contains('\0'))
            throw new ArgumentException("请输入文本，内容不能包含空字符 U+0000。");
        int length = Utf8.GetByteCount(text);
        if (length > Capacity(bgra.Length / 4))
            throw new ArgumentException("文本超出图片容量，请缩短内容或换一张大图。");

        int size = length + 1;
        var payload = new byte[size + ((size + Data - 1) / Data) * Parity];
        Utf8.GetBytes(text, payload);
        var encoder = new ReedSolomonEncoder(GenericGF.QR_CODE_FIELD_256);
        for (int start = 0, check = size; start < size; start += Data, check += Parity)
            Encode(encoder, payload.AsSpan(start, Math.Min(Data, size - start)), payload.AsSpan(check, Parity));

        // A fixed tail lets us recover length and CRC even when the terminator is damaged.
        var footer = new byte[FooterSize];
        "ELS1"u8.CopyTo(footer);
        BinaryPrimitives.WriteInt32LittleEndian(footer.AsSpan(4), length);
        BinaryPrimitives.WriteUInt32LittleEndian(footer.AsSpan(8), Crc32.HashToUInt32(payload.AsSpan(0, length)));
        Encode(encoder, footer.AsSpan(0, 12), footer.AsSpan(12));
        WriteBytes(bgra, 0, payload);
        WriteBytes(bgra, bgra.Length / 4 * 3 / 8 - FooterSize, footer);
    }

    public static Extraction Read(byte[] bgra)
    {
        int capacity = Capacity(bgra.Length / 4);
        if (capacity == 0)
            throw new InvalidDataException("图片太小，无法容纳 EasyLSB 文本。");

        var decoder = new ReedSolomonDecoder(GenericGF.QR_CODE_FIELD_256);
        byte[] footer = ReadBytes(bgra, bgra.Length / 4 * 3 / 8 - FooterSize, FooterSize);
        int corrected = Repair(decoder, footer.AsSpan(0, 12), footer.AsSpan(12));
        if (corrected < 0 || !footer.AsSpan(0, 4).SequenceEqual("ELS1"u8))
            throw new InvalidDataException("未找到 EasyLSB 文本，或图片已损坏。请使用未压缩的原图。");

        int length = BinaryPrimitives.ReadInt32LittleEndian(footer.AsSpan(4));
        if (length < 1 || length > capacity)
            throw new InvalidDataException("图片中的文本长度无效。");

        int size = length + 1;
        byte[] payload = ReadBytes(bgra, 0, size + ((size + Data - 1) / Data) * Parity);
        for (int start = 0, check = size; start < size; start += Data, check += Parity)
        {
            int count = Repair(decoder, payload.AsSpan(start, Math.Min(Data, size - start)), payload.AsSpan(check, Parity));
            if (count < 0)
                throw new InvalidDataException("图片损坏超过纠错范围，请使用原图。");
            corrected += count;
        }

        if (payload[length] != 0 || payload.AsSpan(0, length).Contains((byte)0) ||
            Crc32.HashToUInt32(payload.AsSpan(0, length)) != BinaryPrimitives.ReadUInt32LittleEndian(footer.AsSpan(8)))
            throw new InvalidDataException("文本完整性校验失败，请使用原图。");
        return new Extraction(Utf8.GetString(payload, 0, length), corrected);
    }

    private static void Encode(ReedSolomonEncoder encoder, ReadOnlySpan<byte> data, Span<byte> parity)
    {
        var block = new int[data.Length + Parity];
        for (int i = 0; i < data.Length; i++) block[i] = data[i];
        encoder.encode(block, Parity);
        for (int i = 0; i < Parity; i++) parity[i] = (byte)block[data.Length + i];
    }

    private static int Repair(ReedSolomonDecoder decoder, Span<byte> data, ReadOnlySpan<byte> parity)
    {
        var block = new int[data.Length + Parity];
        for (int i = 0; i < data.Length; i++) block[i] = data[i];
        for (int i = 0; i < Parity; i++) block[data.Length + i] = parity[i];
        if (!decoder.decodeWithECCount(block, Parity, out int count)) return -1;
        for (int i = 0; i < data.Length; i++) data[i] = (byte)block[i];
        return count;
    }

    private static int Channel(int bit) => (bit / 3) * 4 + 2 - bit % 3;

    private static void WriteBytes(byte[] pixels, int offset, ReadOnlySpan<byte> bytes)
    {
        int bit = offset * 8;
        foreach (byte value in bytes)
            for (int shift = 7; shift >= 0; shift--)
            {
                ref byte channel = ref pixels[Channel(bit++)];
                channel = (byte)((channel & 0xfe) | ((value >> shift) & 1));
            }
    }

    private static byte[] ReadBytes(byte[] pixels, int offset, int count)
    {
        var bytes = new byte[count];
        int bit = offset * 8;
        for (int i = 0; i < count; i++)
            for (int shift = 7; shift >= 0; shift--)
                bytes[i] |= (byte)((pixels[Channel(bit++)] & 1) << shift);
        return bytes;
    }
}
