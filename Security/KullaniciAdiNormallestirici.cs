using System.Diagnostics.CodeAnalysis;
using Microsoft.AspNetCore.Identity;

namespace VeterinerKlinigi.Security;

public sealed class KullaniciAdiNormallestirici : ILookupNormalizer
{
    private readonly UpperInvariantLookupNormalizer standart = new();

    [return: NotNullIfNotNull(nameof(name))]
    public string? NormalizeName(string? name)
    {
        var anahtar = standart.NormalizeName(name);
        // Önceden e-postayla oluşturulan kullanıcı adlarının kayıtlı anahtarlarını koru.
        if (anahtar == null || anahtar.Contains('@')) return anahtar;
        return anahtar.Replace('ı', 'I').Replace('İ', 'I');
    }

    [return: NotNullIfNotNull(nameof(email))]
    public string? NormalizeEmail(string? email) => standart.NormalizeEmail(email);
}
