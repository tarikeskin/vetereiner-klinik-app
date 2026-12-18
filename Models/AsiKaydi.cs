namespace VeterinerKlinigi.Models;

public sealed class AsiKaydi
{
    public int Id { get; set; }
    public int EvcilHayvanId { get; set; }
    public EvcilHayvan EvcilHayvan { get; set; } = null!;
    public string Ad { get; set; } = "";
    public DateOnly UygulamaTarihi { get; set; }
    public DateOnly? SonrakiDozTarihi { get; set; }
    public DateOnly? OkunanHatirlatmaTarihi { get; set; }
}
