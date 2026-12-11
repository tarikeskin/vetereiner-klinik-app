namespace VeterinerKlinigi.Models;

public sealed class RandevuBildirimi
{
    public int RandevuId { get; set; }
    public Randevu Randevu { get; set; } = null!;
    public RandevuDurumu Durum { get; set; }
    public DateTime OlusmaZamani { get; set; }
    public bool Okundu { get; set; }
}

public sealed record RandevuBildirimiSatiri(int RandevuId, string HayvanAdi, string HizmetAdi,
    RandevuDurumu Durum, DateTime OlusmaZamani, bool Okundu)
{
    public string Baslik => Durum switch
    {
        RandevuDurumu.Onaylandi => "Randevu onaylandı",
        RandevuDurumu.Reddedildi => "Randevu reddedildi",
        RandevuDurumu.Tamamlandi => "Randevu tamamlandı",
        _ => "Randevu durumu güncellendi"
    };
}
