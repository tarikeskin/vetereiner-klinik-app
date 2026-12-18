using System.ComponentModel.DataAnnotations;

namespace VeterinerKlinigi.Models;

public enum RandevuDurumu
{
    Bekliyor,
    Onaylandi,
    Reddedildi,
    Tamamlandi
}

public sealed class Randevu
{
    public const int HazirlikNotuAzamiUzunluk = 2000;
    public const int MuayeneNotuAzamiUzunluk = 3000;

    public int Id { get; set; }
    public int EvcilHayvanId { get; set; }
    public EvcilHayvan EvcilHayvan { get; set; } = null!;
    public int HizmetId { get; set; }
    public Hizmet Hizmet { get; set; } = null!;
    public int VeterinerId { get; set; }
    public Veteriner Veteriner { get; set; } = null!;
    public DateTime Baslangic { get; set; }
    public DateTime Bitis { get; set; }
    public int SureDakika { get; set; }
    public decimal Ucret { get; set; }
    public RandevuDurumu Durum { get; set; }
    public DateTime? TalepZamani { get; set; }
    [MaxLength(HazirlikNotuAzamiUzunluk)]
    public string? HazirlikNotu { get; set; }
    [MaxLength(MuayeneNotuAzamiUzunluk)]
    public string? MuayeneNotu { get; set; }
    public DateTime? TamamlanmaZamani { get; set; }
    public DateTime? OkunanHatirlatmaBaslangici { get; set; }
    public List<RandevuBildirimi> Bildirimler { get; set; } = [];
    public List<RandevuHazirlikMaddesi> HazirlikMaddeleri { get; set; } = [];

    public string DurumMetni => Durum switch
    {
        RandevuDurumu.Onaylandi => "Onaylandı",
        RandevuDurumu.Reddedildi => "Reddedildi",
        RandevuDurumu.Tamamlandi => "Tamamlandı",
        _ => "Bekliyor"
    };

    public bool UyeDuzenleyebilir(DateTime simdi) => Durum == RandevuDurumu.Bekliyor && Baslangic > simdi;

    public bool YonetimDuzenleyebilir => Durum != RandevuDurumu.Tamamlandi;

    public bool HazirlikNotuDuzenlenebilir(DateTime simdi) =>
        (Durum is RandevuDurumu.Bekliyor or RandevuDurumu.Onaylandi) && Baslangic > simdi;

    public bool MuayeneNotuEklenebilir => Durum == RandevuDurumu.Tamamlandi && string.IsNullOrWhiteSpace(MuayeneNotu);
}
