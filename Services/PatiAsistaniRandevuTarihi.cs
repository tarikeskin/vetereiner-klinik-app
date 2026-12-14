using System.Globalization;
using System.Text.RegularExpressions;

namespace VeterinerKlinigi.Services;

internal static partial class PatiAsistaniRandevuTarihi
{
    private static readonly CultureInfo SayisalKultur = CultureInfo.InvariantCulture;
    private static readonly string[] SayisalBicimler = ["yyyy-MM-dd", "d.M.yyyy", "d/M/yyyy"];
    private static readonly string[] GunAdlari = ["pazar", "pazartesi", "sali", "carsamba", "persembe", "cuma", "cumartesi"];
    private static readonly string[] AyAdlari = ["ocak", "subat", "mart", "nisan", "mayis", "haziran", "temmuz", "agustos",
        "eylul", "ekim", "kasim", "aralik"];

    public static DateOnly? Coz(string soru, string metin, DateOnly bugun)
    {
        var tarihler = new HashSet<DateOnly>();
        foreach (Match eslesme in SayisalTarih().Matches(soru))
        {
            if (!DateOnly.TryParseExact(eslesme.Value, SayisalBicimler, SayisalKultur, DateTimeStyles.None, out var tarih))
                return null;
            tarihler.Add(tarih);
        }
        foreach (Match eslesme in YaziTarihi().Matches(metin))
        {
            var yil = eslesme.Groups["yil"].Success
                ? int.Parse(eslesme.Groups["yil"].Value, SayisalKultur) : bugun.Year;
            var ay = Array.IndexOf(AyAdlari, eslesme.Groups["ay"].Value) + 1;
            var gun = int.Parse(eslesme.Groups["gun"].Value, SayisalKultur);
            if (yil < 1 || gun < 1 || gun > DateTime.DaysInMonth(yil, ay)) return null;
            tarihler.Add(new DateOnly(yil, ay, gun));
        }
        if (tarihler.Count > 0) return TekTarih(tarihler);

        if (metin.Contains(" bugun ") || metin.Contains(" bugunku ")) tarihler.Add(bugun);
        if (metin.Contains(" yarin ") || metin.Contains(" yarinki ")) tarihler.Add(bugun.AddDays(1));
        if (metin.Contains(" obur gun ") || metin.Contains(" yarindan sonra ")) tarihler.Add(bugun.AddDays(2));
        var gelecekHafta = metin.Contains(" haftaya ") || metin.Contains(" gelecek hafta ") || metin.Contains(" onumuzdeki hafta ");
        var buHafta = metin.Contains(" bu hafta ");
        var haftaBasi = bugun.AddDays(-PazartesidenFark((int)bugun.DayOfWeek));
        for (var gun = 0; gun < GunAdlari.Length; gun++)
        {
            if (!metin.Contains($" {GunAdlari[gun]} ", StringComparison.Ordinal)) continue;

            if (gelecekHafta || buHafta)
            {
                tarihler.Add(haftaBasi.AddDays(PazartesidenFark(gun) + (gelecekHafta ? 7 : 0)));
                continue;
            }
            var fark = (gun - (int)bugun.DayOfWeek + 7) % 7;
            tarihler.Add(bugun.AddDays(fark == 0 && metin.Contains(" gelecek ") ? 7 : fark));
        }
        return TekTarih(tarihler);
    }

    private static DateOnly? TekTarih(HashSet<DateOnly> tarihler) => tarihler.Count == 1 ? tarihler.Single() : null;

    private static int PazartesidenFark(int gun) => (gun + 6) % 7;

    [GeneratedRegex(@"(?<![0-9])(?:[0-9]{4}-[0-9]{2}-[0-9]{2}|[0-9]{1,2}[./][0-9]{1,2}[./][0-9]{4})(?![0-9])")]
    private static partial Regex SayisalTarih();

    [GeneratedRegex(@"\b(?<gun>[0-9]{1,2}) (?<ay>ocak|subat|mart|nisan|mayis|haziran|temmuz|agustos|eylul|ekim|kasim|aralik)(?: (?<yil>[0-9]{4}))?\b")]
    private static partial Regex YaziTarihi();
}
