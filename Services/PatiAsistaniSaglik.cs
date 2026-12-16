namespace VeterinerKlinigi.Services;

internal static class PatiAsistaniSaglik
{
    private const string RefahRehberi = "https://wsava.org/wp-content/uploads/2025/05/Principles-of-Wellness-FINAL.pdf";
    private static readonly PatiAsistaniKaynak Bakim = new("WSAVA · Evcil hayvan bakım rehberi", RefahRehberi + "#page=5");
    private static readonly PatiAsistaniKaynak Belirtiler = new("Merck Veteriner El Kitabı · Ne zaman veterinere başvurmalı?",
        "https://www.merckvetmanual.com/multimedia/table/when-to-see-a-veterinarian");
    private static readonly PatiAsistaniKaynak Zehirlenme = new("AVMA · Evdeki zehirlenme riskleri",
        "https://www.avma.org/resources/pet-owners/petcare/household-hazards");

    public static PatiAsistaniCevabi? BelirtiYaniti(string metin)
    {
        var zararliMadde = KokVar(metin, "cikolata", "uzum", "ksilitol", "antifriz", "deterjan", "zambak",
            "parasetamol", "ibuprofen", "fare zehri");
        if ((zararliMadde && KokVar(metin, "yedi", "yemis", "yuttu", "yutmus", "icti", "icmis", "yaladi", "temas")) ||
            KokVar(metin, "zehirlen", "zehir yuttu", "insan ilaci yuttu", "fazla ilac verd"))
            return new("Zehirlenme şüphesinde hemen en yakın açık veteriner kliniğini ara. Maddeyi, yaklaşık miktarını ve ne zaman temas ettiğini söyle. Evde kusturmaya çalışma veya veteriner söylemeden ilaç verme.",
                Kaynak: Zehirlenme);

        if (metin.Contains(" acil ", StringComparison.Ordinal) ||
            KokVar(metin, "nefes alam", "nefes almakta zor", "nefes alirken zor", "nefes almakta guc",
                "nefes darligi", "zor nefes", "zor solun", "bogul", "morardi", "nobet", "havale", "bayildi", "bayiliyor",
                "bilinc kayb", "bilinci kapal", "idrar yapam", "cis yapam", "kanama durm", "siddetli kanama",
                "kan kus", "kanli kus", "kanli ishal", "kanli diski", "sicak carpmas", "araba carp", "arac carp"))
            return new("Nefes almada güçlük, nöbet, bilinç kaybı veya idrar yapamama gibi belirtiler acil olabilir. Böyle bir belirti şu anda varsa beklemeden en yakın açık veteriner kliniğini ara.",
                Kaynak: Belirtiler);

        if (zararliMadde)
            return new("Bahsettiğin madde evcil hayvanlar için riskli olabilir. Yediğini veya temas ettiğini düşünüyorsan hemen veteriner kliniğini ara ve maddenin adını söyle.",
                Kaynak: Zehirlenme);

        if (KokVar(metin, "ilac", "antibiyotik", "agri kesici", "sakinlestirici", "kac mg"))
            return new("Evcil hayvanına ilaç, takviye veya insan ilacı vermeden önce veterinerine danış. Bir ürün ya da ilacı yanlışlıkla yuttuysa hemen bir veteriner kliniğini ara ve ambalajını hazır tut.",
                Kaynak: Zehirlenme);

        if (KokVar(metin, "kustu", "kusuyor", "kusma", "ishal", "oksur", "hapsur", "istahsiz", "halsiz",
                "yemiyor", "yemek yemiyor", "mamasini yem", "su icmiyor", "atesi var", "topall",
                "goz akinti", "kanama", "yaralandi", "sismis", "hasta mi", "hastaligi ne"))
            return new("Bu belirtinin nedenini muayene ile değerlendirmek gerekir. Veterinerine ne zaman başladığını, ne sıklıkta olduğunu ve iştahında, su içmesinde ya da tuvaletinde bir değişiklik olup olmadığını söyle. Nefes almakta zorlanıyorsa, kanama şiddetliyse ya da durumu hızla kötüleşiyorsa acil veteriner kliniğini ara.",
                Kaynak: Belirtiler);

        return null;
    }

    public static PatiAsistaniCevabi? GenelBakimYaniti(string metin, bool asiSozcuguVar)
    {
        if (asiSozcuguVar && !KokVar(metin, "sonraki", "gecmis", "kayit", "yapildi", "siradaki", "en son") &&
            (KokVar(metin, "asi nedir", "ne ise yarar", "neden", "hangi asi", "gerekli",
                "asi olmali", "asisi olmali", "yavru kediler", "yavru kopekler") ||
                KokVar(metin, "kediler", "kopekler", "yavru kedi", "yavru kopek")))
            return new("Aşılar bulaşıcı hastalıklara karşı korunmaya yardımcı olur. Aşı planını veteriner, hayvanın yaşına, sağlık durumuna, önceki aşılarına ve karşılaşabileceği risklere göre belirler.",
                Kaynak: new("AVMA · Evcil hayvanlarda aşılar",
                    "https://www.avma.org/resources-tools/pet-owners/petcare/vaccinations"));

        if (KokVar(metin, "dis bakim", "dis firca", "dis temizl", "disler", "agiz bakim", "agiz kok",
                "agzi koku", "tartar"))
            return new("Ağız sağlığı için düzenli veteriner kontrolü yararlıdır. Veterinerin önerdiği fırçalama rutini plağı azaltabilir. Ağız ağrısı, kanayan diş eti ya da kötü koku varsa evde fırçalamaya başlamadan önce veterinerine danış.",
                Kaynak: new("AVMA · Evcil hayvanlarda diş bakımı", "https://www.avma.org/petdental"));

        if (KokVar(metin, "parazit", "pire", "kene", "ic kurt", "dis parazit"))
            return new("Dışarıdan döndüğünde hayvanının tüy ve derisini pire ve kene açısından kontrol et. İç ve dış parazitlerden korunma planını veteriner, hayvanın türüne, yaşına ve yaşam koşullarına göre belirler.",
                Kaynak: Bakim);

        if (KokVar(metin, "beslen", "besle", "mama", "diyet", "porsiyon", "ideal kilo", "kilolu",
                "kilo ver", "kilo al", "zayifla", "kilosu normal", "agirligi normal", "kac kilo olmali",
                "ne yer", "ne yemeli", "ne kadar su", "su ihtiyac", "su kab", "su icmeli"))
            return new("Türüne ve yaşam evresine uygun, tam ve dengeli bir mama seç. Taze suyu her zaman erişilebilir tut ve kapları düzenli temizle. Porsiyon ve hedef ağırlık için veterinerinle hayvanının vücut kondisyonunu değerlendir.",
                Kaynak: Bakim);

        if (KokVar(metin, "egzersiz", "oyun", "aktivite", "yuruyus", "gezdir", "hareket ihtiyac", "sikiliyor"))
            return new("Hayvanına türüne uygun oyun, hareket ve çevresini keşfetme fırsatları sağla. Aktiviteyi yaşına ve sağlık durumuna göre ayarla. Yeni bir hareket isteksizliği veya ağrı gözlersen veterinerine danış.",
                Kaynak: new("WSAVA · Hareket ve hayvan refahı", RefahRehberi + "#page=14"));

        if (KokVar(metin, "tuy bakim", "tuylerini tara", "tuy dok", "tirnak bakim", "tirnak kes",
                "banyo", "yikama", "deri bakim"))
            return new("Tüyleri düzenli tara ve deride yara, parazit veya bölgesel tüy kaybı olup olmadığını gözle. Tüy bakımı türüne ve tüy yapısına göre değişir. Belirgin dökülme veya deri sorunu varsa veterinerine danış.",
                Kaynak: Bakim);

        if (KokVar(metin, "rutin kontrol", "genel saglik", "hayvan sagligi", "koruyucu bakim", "veteriner kontrol",
                "ne siklikla veteriner", "ne zaman veterinere", "hangi belirtiler"))
            return new("Düzenli veteriner kontrolleri, dengeli beslenme, taze su, türe uygun hareket ve parazitlerden korunma günlük sağlığı destekler. Kontrol sıklığını hayvanın yaşına ve sağlık durumuna göre veterinerinle belirle.",
                Kaynak: Bakim);

        return null;
    }

    public static bool KokVar(string metin, params string[] kokler) =>
        kokler.Any(kok => metin.Contains($" {kok}", StringComparison.Ordinal));
}
