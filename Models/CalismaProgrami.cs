using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Mvc.ModelBinding;

namespace VeterinerKlinigi.Models;

public class KlinikGunu
{
    public DayOfWeek Gun { get; set; }
    public TimeOnly Acilis { get; set; }
    public TimeOnly Kapanis { get; set; }
}

public class Veteriner
{
    public int Id { get; set; }
    public string? KullaniciId { get; set; }
    [Required, StringLength(100)]
    public string Ad { get; set; } = "";
    [Required, StringLength(120)]
    public string Uzmanlik { get; set; } = "";
}

public class HizmetSaati
{
    public int Id { get; set; }
    [BindRequired]
    public int VeterinerId { get; set; }
    [BindRequired]
    public int HizmetId { get; set; }
    [BindRequired]
    public DayOfWeek Gun { get; set; }
    [BindRequired]
    public TimeOnly Baslangic { get; set; }
    [BindRequired]
    public TimeOnly Bitis { get; set; }
}

public static class Hafta
{
    public static readonly DayOfWeek[] Gunler = [DayOfWeek.Monday, DayOfWeek.Tuesday,
        DayOfWeek.Wednesday, DayOfWeek.Thursday, DayOfWeek.Friday, DayOfWeek.Saturday, DayOfWeek.Sunday];
    public static string Ad(DayOfWeek gun) =>
        System.Globalization.CultureInfo.GetCultureInfo("tr-TR").DateTimeFormat.GetDayName(gun);
}

public record ProgramSayfasi(List<KlinikGunu> Klinik, List<Veteriner> Hekimler,
    List<Hizmet> Hizmetler, List<HizmetSaati> Saatler);

public record HekimSaatleri(int VeterinerId, string Ad, string Uzmanlik, List<string> Saatler);
public record SaatSorgusu(List<KlinikGunu> Klinik, List<Hizmet> Hizmetler, int? HizmetId,
    DateOnly Tarih, List<HekimSaatleri> Sonuc);
public record SaatFormu(HizmetSaati Saat, List<Hizmet> Hizmetler);
