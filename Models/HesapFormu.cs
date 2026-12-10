using System.ComponentModel.DataAnnotations;

namespace VeterinerKlinigi.Models;

public class HesapFormu
{
    [Required, EmailAddress, Display(Name = "E-posta")]
    public string Email { get; set; } = "";

    [Required, DataType(DataType.Password), Display(Name = "Parola")]
    public string Parola { get; set; } = "";
}
