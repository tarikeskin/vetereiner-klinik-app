namespace VeterinerKlinigi.Models;

public sealed record UyeHastaDetayi(EvcilHayvan Hayvan, AsiTakvimi Takvim, IReadOnlyList<MuayeneGecmisiSatiri> Muayeneler);

public sealed record MuayeneGecmisiSatiri(string HizmetAdi, string HekimAdi, DateTime Tarih, string? Not);
