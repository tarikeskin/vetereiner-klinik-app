namespace VeterinerKlinigi.Models;

public sealed class EvcilHayvanFotografi
{
    public const int BoyutSiniri = 2 * 1024 * 1024;

    public int EvcilHayvanId { get; set; }
    public string IcerikTuru { get; set; } = "";
    public byte[] Veri { get; set; } = [];

    public static string? IcerikTurunuBul(ReadOnlySpan<byte> veri)
    {
        if (veri.Length < 16) return null;
        if (veri.StartsWith(new byte[] { 0xff, 0xd8, 0xff })) return "image/jpeg";
        if (veri.StartsWith(new byte[] { 0x89, 0x50, 0x4e, 0x47, 0x0d, 0x0a, 0x1a, 0x0a }) &&
            veri[12..16].SequenceEqual("IHDR"u8)) return "image/png";
        if (veri[..4].SequenceEqual("RIFF"u8) && veri[8..12].SequenceEqual("WEBP"u8) &&
            (veri[12..16].SequenceEqual("VP8 "u8) || veri[12..16].SequenceEqual("VP8L"u8) ||
                veri[12..16].SequenceEqual("VP8X"u8))) return "image/webp";
        return null;
    }
}
