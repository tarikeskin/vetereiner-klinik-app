namespace VeterinerKlinigi.Models;

public enum RandevuDurumu
{
    Bekliyor,
    Onaylandi,
    Reddedildi
}

public sealed class Randevu
{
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

    public string DurumMetni => Durum switch
    {
        RandevuDurumu.Onaylandi => "Onaylandı",
        RandevuDurumu.Reddedildi => "Reddedildi",
        _ => "Bekliyor"
    };

    public bool UyeDuzenleyebilir(DateTime simdi) => Durum == RandevuDurumu.Bekliyor && Baslangic > simdi;
}
