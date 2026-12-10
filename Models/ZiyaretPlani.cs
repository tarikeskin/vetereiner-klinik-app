namespace VeterinerKlinigi.Models;

public sealed class ZiyaretPlani
{
    public string UyeId { get; set; } = "";
    public int HizmetId { get; set; }
    public DateOnly Tarih { get; set; }
}
