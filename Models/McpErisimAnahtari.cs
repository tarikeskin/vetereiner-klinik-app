using System.ComponentModel.DataAnnotations;

namespace VeterinerKlinigi.Models;

public sealed class McpErisimAnahtari
{
    public string UyeId { get; set; } = "";

    [MaxLength(64)]
    public string AnahtarOzeti { get; set; } = "";

    public DateTime SonKullanmaZamaniUtc { get; set; }
}

public sealed record McpErisimSayfasi(DateTime? SonKullanmaZamaniUtc, string? Anahtar = null);
