using Microsoft.AspNetCore.Identity;
using System.ComponentModel.DataAnnotations;
using System.Globalization;

namespace VeterinerKlinigi.Models;

public sealed class EvcilHayvan
{
    public const int SaglikNotuSiniri = 500;

    public int Id { get; set; }
    public string SahipId { get; set; } = "";
    public IdentityUser Sahip { get; set; } = null!;
    public string Ad { get; set; } = "";
    public string Tur { get; set; } = "";
    public string Irk { get; set; } = "";
    public DateOnly DogumTarihi { get; set; }
    public decimal Kilo { get; set; }
    [MaxLength(SaglikNotuSiniri)]
    public string? Alerjiler { get; set; }
    [MaxLength(SaglikNotuSiniri)]
    public string? DuzenliIlaclar { get; set; }
    public List<AsiKaydi> AsiKayitlari { get; set; } = [];

    public string TurSimgesi
    {
        get
        {
            var tur = Tur.Normalize().ToLower(CultureInfo.GetCultureInfo("tr-TR"))
                .Replace('ı', 'i').Replace('ö', 'o').Replace('ü', 'u').Replace('ş', 's').Replace('ğ', 'g');
            var kelimeler = tur.Split([' ', '\t', '/', '-', ',', '(', ')'], StringSplitOptions.RemoveEmptyEntries);
            if (kelimeler.Any(k => k is "kedi" or "kedisi" or "cat")) return "kedi";
            if (kelimeler.Any(k => k is "kopek" or "kopegi" or "dog")) return "kopek";
            if (kelimeler.Any(k => k is "kus" or "kusu" or "papagan" or "kanarya" or "bird")) return "kus";
            return "diger";
        }
    }
}
