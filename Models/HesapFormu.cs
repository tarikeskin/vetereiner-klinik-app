using System.ComponentModel.DataAnnotations;

namespace VeterinerKlinigi.Models;

public class HesapFormu
{
    [Required, EmailAddress, Display(Name = "E-posta")]
    public string Email { get; set; } = "";

    [Required, DataType(DataType.Password), Display(Name = "Parola")]
    public string Parola { get; set; } = "";
}

public sealed class KullaniciAdiFormu
{
    public const int AzamiUzunluk = 32;

    [Display(Name = "Kullanıcı adı")]
    [StringLength(AzamiUzunluk, ErrorMessage = "Kullanıcı adı en fazla {1} karakter olabilir.")]
    [RegularExpression(@"[a-zA-Z0-9çÇğĞıİöÖşŞüÜ][a-zA-Z0-9çÇğĞıİöÖşŞüÜ ._-]*",
        ErrorMessage = "Harf veya rakamla başla. Boşluk, nokta, tire ve alt çizgi de kullanabilirsin.")]
    public string? KullaniciAdi { get; set; }
}
