using System.ComponentModel.DataAnnotations;

namespace VeterinerKlinigi.Models;

public sealed class RandevuHazirlikMaddesi
{
    public const int AzamiUzunluk = 200;
    public const int ListeSiniri = 20;

    public int Id { get; set; }
    public int RandevuId { get; set; }
    public Randevu Randevu { get; set; } = null!;
    [MaxLength(AzamiUzunluk)]
    public string Metin { get; set; } = "";
    public bool Tamamlandi { get; set; }
}
