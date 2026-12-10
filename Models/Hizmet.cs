using System.ComponentModel.DataAnnotations;

namespace VeterinerKlinigi.Models;

public sealed class Hizmet
{
    public int Id { get; set; }

    [Required, StringLength(80), Display(Name = "Hizmet adı")]
    public string Ad { get; set; } = "";

    [Required, StringLength(400), Display(Name = "Açıklama")]
    public string Aciklama { get; set; } = "";

    [Range(1, 1440), Display(Name = "Süre (dakika)")]
    public int SureDakika { get; set; }

    [Range(typeof(decimal), "0", "1000000"), Display(Name = "Ücret (₺)")]
    public decimal Ucret { get; set; }
}
