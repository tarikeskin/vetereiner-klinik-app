using Microsoft.AspNetCore.Identity;

namespace VeterinerKlinigi.Models;

public sealed class EvcilHayvan
{
    public int Id { get; set; }
    public string SahipId { get; set; } = "";
    public IdentityUser Sahip { get; set; } = null!;
    public string Ad { get; set; } = "";
    public string Tur { get; set; } = "";
    public string Irk { get; set; } = "";
    public DateOnly DogumTarihi { get; set; }
    public decimal Kilo { get; set; }
    public List<AsiKaydi> AsiKayitlari { get; set; } = [];
}
