namespace VeterinerKlinigi.Models;

public sealed record UyeHastaDetayi(EvcilHayvan Hayvan, AsiTakvimi Takvim, IReadOnlyList<MuayeneGecmisiSatiri> Muayeneler,
    bool FotografVar);

public sealed record MuayeneGecmisiSatiri(string HizmetAdi, string HekimAdi, DateTime Tarih, string? Not);

public sealed record HayvanSaglikKarti(EvcilHayvan Hayvan, DateTime? SonMuayene, AsiKaydi? YaklasanDoz, string? FotografAdresi);
