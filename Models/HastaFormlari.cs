using System.ComponentModel.DataAnnotations;

namespace VeterinerKlinigi.Models;

public sealed class EvcilHayvanFormu
{
    [Required(ErrorMessage = "Evcil hayvanın adını girin."), StringLength(80), Display(Name = "Ad")]
    public string Ad { get; set; } = "";

    [Required(ErrorMessage = "Hayvanın türünü girin."), StringLength(60), Display(Name = "Tür")]
    public string Tur { get; set; } = "";

    [Required(ErrorMessage = "Hayvanın ırkını girin."), StringLength(80), Display(Name = "Irk")]
    public string Irk { get; set; } = "";

    [Required(ErrorMessage = "Doğum tarihini girin."), DataType(DataType.Date), Display(Name = "Doğum tarihi")]
    public DateOnly? DogumTarihi { get; set; }

    [Required(ErrorMessage = "Ağırlığı kilogram olarak girin."), Display(Name = "Ağırlık (kg)")]
    public decimal? Kilo { get; set; }
}

public sealed class AsiFormu
{
    [Required(ErrorMessage = "Aşının adını girin."), StringLength(100), Display(Name = "Aşı adı")]
    public string Ad { get; set; } = "";

    [Required(ErrorMessage = "Uygulama tarihini girin."), DataType(DataType.Date), Display(Name = "Uygulama tarihi")]
    public DateOnly? UygulamaTarihi { get; set; }

    [DataType(DataType.Date), Display(Name = "Sonraki doz tarihi (varsa)")]
    public DateOnly? SonrakiDozTarihi { get; set; }
}

public sealed record EvcilHayvanDuzenleme(int? Id, EvcilHayvanFormu Form);
public sealed record AsiDuzenleme(EvcilHayvan Hayvan, int? Id, AsiFormu Form);
public sealed record AsiYonetimSatiri(int Id, string Ad, string Tur, string Irk, string? SahipEposta);
public sealed record HastaDetayi(EvcilHayvan Hayvan, AsiTakvimi Takvim, string? SahipEposta = null);
public sealed record AsiTakvimi(IReadOnlyList<AsiKaydi> Gecmis, IReadOnlyList<AsiKaydi> SonrakiDozlar, DateOnly Bugun);
public sealed record AsiTakvimiPaneli(AsiTakvimi Takvim, bool Duzenlenebilir = false);
