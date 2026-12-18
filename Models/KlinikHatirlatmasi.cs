namespace VeterinerKlinigi.Models;

public enum HatirlatmaTuru { Randevu, Asi }

public sealed record KlinikHatirlatmasi(HatirlatmaTuru Tur, int KayitId, int EvcilHayvanId, string HayvanAdi,
    string Konu, DateTime Tarih, bool Okundu);

public sealed record UyeBildirimleri(IReadOnlyList<RandevuBildirimiSatiri> RandevuBildirimleri,
    IReadOnlyList<KlinikHatirlatmasi> Hatirlatmalar);
