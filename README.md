# Pati Randevu — Veteriner Kliniği Randevu ve Hasta Takip Sistemi

- Öğrenci numarası ve ad soyad — Eklenecek
- Ders grubu — Eklenecek
- GitHub deposu — [vetereiner-klinik-app](https://github.com/tarikeskin/vetereiner-klinik-app)

Pati Randevu, tek bir veteriner kliniğinin hizmetlerini, hekim çalışma programlarını ve randevularını yönetir. Üyeler evcil hayvanlarının sağlık kayıtlarını takip eder ve randevu taleplerini gönderir. Hekimler randevularını günlük takvimden yönetir. Yönetim hizmet bazındaki randevu sayılarını ve ciroyu raporlar. Uygulama, aynı klinik işlevlerini yetkili istemcilere üç MCP aracı olarak sunar.

| Rol | Başlıca işlemler |
| --- | --- |
| Admin | Hizmet, klinik saati, hekim, aşı ve randevu yönetimi, hazırlık listesi, günlük takvim ve ciro raporu |
| Veteriner | Kendi günlük takvimi, atanmış randevularda onay veya ret, hazırlık listesi ve notu, muayene kaydı |
| Üye | Evcil hayvan ve randevu yönetimi, sağlık kartı, hazırlık maddelerini işaretleme, bildirimler, Pati Asistanı ve MCP erişimi |

![Pati Randevu giriş ekranı](docs/ekran-goruntuleri/giris.png)

Rapordaki uygulama ekranları örnek hesaplar ve geçici klinik kayıtlarıyla alınmıştır.

Giriş ve Hizmetler sayfalarında **Hakkımızda** bölümü kaydırmayla açılır. Randevu formu ve ayrıntıları seçilen hayvanın türüne göre hareketli bir baş illüstrasyonu gösterir. Arayüz, tarayıcının azaltılmış hareket tercihini destekler.

![Kaydırmayla ilerleyen Hakkımızda bölümü ve köpek illüstrasyonu](docs/ekran-goruntuleri/hakkimizda.png)

## Teknolojiler ve mimari

| Katman | Uygulamadaki görevi |
| --- | --- |
| ASP.NET Core MVC, .NET 10 LTS ve C# | Razor görünümleri, rol bazlı paneller, REST uçları ve sunucu doğrulaması |
| Bootstrap 5, HTML5, CSS3, JavaScript ve jQuery | Duyarlı arayüz, form doğrulaması ve dinamik rapor sonuçları |
| ASP.NET Core Identity | Üyelik, oturum ve Admin, Veteriner, Üye rolleri |
| EF Core Code First, LINQ ve SQLite | Veri modeli, migration’lar, filtreleme ve kayıt işlemleri |
| `ModelContextProtocol.AspNetCore` | HTTP üzerinden yetkili MCP bağlantısı ve araç çağrıları |

MVC, REST ve MCP aynı servis katmanını kullanır. `HizmetKatalogu` hizmetleri, `CalismaTakvimi` uygun saatleri, `HastaTakibi` sağlık kayıtlarını, `RandevuIslemleri` kayıt ve durum değişikliklerini yönetir. Böylece web formundan ve MCP’den gelen randevular aynı çakışma kurallarına tabi olur. HTML ve jQuery doğrulamasına ek olarak sunucu alanları, tarihleri ve kayıt sahipliğini denetler.

## Yerelde çalıştırma

.NET 10 SDK ile proje dizininde çalıştırın.

```powershell
dotnet restore
dotnet run --launch-profile http
```

İlk açılışta EF Core migration’ları uygulanır, proje klasöründe `klinik.db` oluşur ve üç örnek hizmet eklenir. Giriş ekranından e-posta ve parolanızla oturum açın veya **Üye ol** bağlantısını kullanın. Oturum açınca rolünüze ait panel açılır. [Uygulamayı açın](http://localhost:5192)

Üyeler kayıt sırasında kullanıcı adı seçebilir ve üst menüdeki **Hesap ayarları** ekranından adlarını değiştirebilir. Ad alanı boşsa menüde e-posta adresinin `@` işaretinden önceki kısmı görünür. Veteriner hesabında üst menü, hekim kaydındaki adı **Dr. Ad Soyad** biçiminde gösterir.

### Ders sunumu için yönetici hesabı

İlk kurulumda, uygulamayı başlatacağınız PowerShell oturumunda aşağıdaki değerleri ayarlayın. E-posta adresinde kendi öğrenci numaranızı kullanın.

```powershell
$env:Admin__Email = 'ogrencinumarasi@sakarya.edu.tr'
$env:Admin__Parola = 'sau'
dotnet run --launch-profile http
```

Bu kurulum Development ortamında çalışır. Hesap veritabanına kaydedildikten sonra sonraki açılışlarda bu değişkenler gerekmez. **Yönetim** bağlantısı yöneticiye hizmet, çalışma saati ve aşı yönetimi, rapor sonuçlama ve ciro ekranlarını açar. Normal kayıt işlemi **Üye** rolü verir ve **Üye paneli** ekranını açar.

## Veri modeli

```mermaid
erDiagram
    AspNetUsers ||--o{ AspNetUserRoles : alir
    AspNetRoles ||--o{ AspNetUserRoles : kapsar
    AspNetUsers ||--o{ EvcilHayvanlar : kaydeder
    AspNetUsers ||--o| ZiyaretPlanlari : saklar
    AspNetUsers ||--o| McpErisimAnahtarlari : yetkilendirir
    Hizmetler ||--o{ ZiyaretPlanlari : secilir
    EvcilHayvanlar ||--o{ AsiKayitlari : icerir
    EvcilHayvanlar ||--o| EvcilHayvanFotograflari : goruntusu
    AspNetUsers o|--o| Veterinerler : hekim_hesabi
    Veterinerler ||--o{ HizmetSaatleri : gorev_alir
    Hizmetler ||--o{ HizmetSaatleri : sunulur
    EvcilHayvanlar ||--o{ Randevular : randevu_alir
    Veterinerler ||--o{ Randevular : muayene_eder
    Hizmetler ||--o{ Randevular : secilir
    Randevular ||--o{ RandevuBildirimleri : olusturur
    Randevular ||--o{ RandevuHazirlikMaddeleri : hazirlik_listesi
    AspNetUsers {
        string Id PK
        string Email
        string UserName
    }
    AspNetRoles {
        string Id PK
        string Name
    }
    AspNetUserRoles {
        string UserId PK, FK
        string RoleId PK, FK
    }
    Randevular {
        int Id PK
        int EvcilHayvanId FK
        int VeterinerId FK
        int HizmetId FK
        datetime Baslangic
        datetime Bitis
        int SureDakika
        decimal Ucret
        int Durum
        datetime TalepZamani
        string HazirlikNotu
        string MuayeneNotu
        datetime TamamlanmaZamani
        datetime OkunanHatirlatmaBaslangici
    }
    RandevuHazirlikMaddeleri {
        int Id PK
        int RandevuId FK
        string Metin
        boolean Tamamlandi
    }
    RandevuBildirimleri {
        int RandevuId PK, FK
        int Durum PK
        datetime OlusmaZamani
        boolean Okundu
    }
    EvcilHayvanlar {
        int Id PK
        string SahipId FK
        string Ad
        string Tur
        string Irk
        date DogumTarihi
        decimal Kilo
        string Alerjiler
        string DuzenliIlaclar
    }
    EvcilHayvanFotograflari {
        int EvcilHayvanId PK, FK
        string IcerikTuru
        blob Veri
    }
    AsiKayitlari {
        int Id PK
        int EvcilHayvanId FK
        string Ad
        date UygulamaTarihi
        date SonrakiDozTarihi
        date OkunanHatirlatmaTarihi
    }
    KlinikGunleri {
        int Gun PK
        time Acilis
        time Kapanis
    }
    Veterinerler {
        int Id PK
        string KullaniciId FK, UK
        string Ad
        string Uzmanlik
    }
    HizmetSaatleri {
        int Id PK
        int VeterinerId FK
        int HizmetId FK
        int Gun
        time Baslangic
        time Bitis
    }
    Hizmetler {
        int Id PK
        string Ad
        string Aciklama
        int SureDakika
        decimal Ucret
    }
    McpErisimAnahtarlari {
        string UyeId PK, FK
        string AnahtarOzeti UK
        datetime SonKullanmaZamaniUtc
    }
    ZiyaretPlanlari {
        string UyeId PK, FK
        int HizmetId FK
        date Tarih
    }
```

Identity tabloları hesapları ve rol üyeliklerini tutar. `KlinikGunleri` kliniğin haftalık saatlerini, `HizmetSaatleri` hekim ve hizmet bazında uygunluğu kaydeder. `Randevular` hizmetin o andaki süresini ve ücretini saklar. Durum değişiklikleri bir randevu ve durum çifti için bir kez `RandevuBildirimleri` tablosuna yazılır. Hazırlık maddeleri randevuya, yüklenen fotoğraf ise evcil hayvana bağlı ayrı bir kayıttır. Yaklaşan randevu ve aşı hatırlatmaları kayıtlı tarihlerden hesaplanır. Okundu alanları, kullanıcının hangi tarih için hatırlatmayı açtığını korur. Migration araçları için `dotnet tool restore` çalıştırın.

## REST API

| Uç | Erişim | İstek ve sonuç |
| --- | --- | --- |
| `GET /api/hizmetler` | Oturum açmış kullanıcı | `enFazlaDakika` ile filtrelenen hizmet DTO’ları |
| `GET /api/raporlar/randevular` | Admin | `baslangic`, `bitis` ve isteğe bağlı `hizmetId` ile filtrelenen randevu ve ciro özeti |
| `GET /PatiAsistani/Asilar` | Üye | `evcilHayvanId` ile kendi hayvanının aşı geçmişi ve sonraki dozları |
| `GET /PatiAsistani/Saatler` | Üye | `evcilHayvanId`, `hizmetId`, `tarih` ile hekim ve saat seçenekleri |
| `POST /PatiAsistani/Talep` | Üye | `evcilHayvanId`, `hizmetId`, `tarih` ve `slot` form alanları. Oluşturulduğunda `201` ve `Location`, çakışmada `409` döner. |

Pati Asistanı’nın talep formu `slot` değerini `veterinerId|HH:mm` biçiminde ve oturumun doğrulama belirteciyle gönderir.

`GET /api/hizmetler`, oturum açmış kullanıcıya kayıtlı hizmetlerin DTO listesini döndürür. İsteğe bağlı `enFazlaDakika` parametresi süreyi LINQ ile veritabanında filtreler. Kabul edilen aralık 1–1440 dakikadır. Geçersiz parametre HTTP 400, boş sonuç HTTP 200 ve boş liste döndürür.

Örnek istek — `GET /api/hizmetler?enFazlaDakika=20`

Başlangıç verisiyle yanıt:

```json
[{"id":2,"ad":"Aşı","aciklama":"Aşı uygulaması ve sonraki dozun planlanması.","sureDakika":20,"ucret":700}]
```

**Yönetim → Randevu raporları** ekranı, `GET /api/raporlar/randevular` üzerinden veriyi sayfayı yenilemeden getirir. Başlangıç ve bitiş tarihleri randevu tarihine göre ve sınırlar dahil filtrelenir. `hizmetId` isteğe bağlıdır. API, hizmet bazında toplam randevuyu ve durumlara göre sayıları döndürür. Ciro, tamamlanan randevulardaki kayıtlı hizmet ücretlerinin toplamıdır.

Örnek istek — `GET /api/raporlar/randevular?baslangic=2026-12-01&bitis=2026-12-12&hizmetId=1`

Bir tamamlanmış genel muayene varsa örnek HTTP 200 yanıtı aşağıdaki gibidir.

```json
{
  "baslangic": "2026-12-01",
  "bitis": "2026-12-12",
  "toplamRandevu": 1,
  "tamamlananRandevu": 1,
  "ciro": 900,
  "hizmetler": [
    { "hizmetId": 1, "hizmetAdi": "Genel muayene", "toplamRandevu": 1,
      "bekleyen": 0, "onaylanan": 0, "reddedilen": 0, "tamamlanan": 1, "ciro": 900 }
  ]
}
```

Geçersiz filtreler HTTP 400, yönetici yetkisi bulunmayan oturumlar HTTP 403 döndürür. Eşleşen randevu olmadığında sonuç HTTP 200, sıfır toplam ve boş hizmet listesidir.

![Yönetici raporunda tarih ve hizmet filtreleri ile randevu ve ciro tablosu](docs/ekran-goruntuleri/randevu-raporlari.png)

## Klinik ve hekim programı

**Yönetim → Çalışma programı** ekranında haftanın her günü için açılış, kapanış veya kapalı gün seçilir. Başlangıç programı hafta içi 09.00–18.00, hafta sonu kapalıdır. Yönetici, hekimi adı ve uzmanlığıyla ekler. Hekimin adına tıklayarak her hizmet için bir veya daha fazla haftalık saat aralığı tanımlayabilir. Örneğin öğle arası için aynı güne iki ayrı aralık girilebilir.

Ana sayfadaki **Çalışma saatleri** bağlantısı ve hizmet detay sayfaları, tarih ve hizmet seçimine göre hekimleri ve başlangıç saatlerini gösterir. Hesaplama İstanbul saatini, klinik programını ve hizmetin tam süresini kullanır. Örneğin 10.00–11.10 aralığında 30 dakikalık bir hizmet için 10.00 ve 10.30 listelenir. Hekimin aynı zaman aralığında verebildiği farklı hizmetler alternatif olarak tanımlanabilir.

## Evcil hayvan ve aşı takibi

- **Üye paneli** üzerinden üyeler birden fazla evcil hayvan ekleyebilir. Ad, tür, ırk, doğum tarihi ve kilogram cinsinden ağırlık kaydedilir. Üyeler kendi hayvanlarının bilgilerini düzenleyebilir. Randevu kaydı olmayan hayvan, onay ekranından aşı geçmişiyle birlikte silinebilir.
- Hayvanın **Sağlık kayıtlarını aç** bağlantısı aşı geçmişini, sonraki dozları ve muayene geçmişini gösterir. Her aşı için en son uygulamanın sonraki doz tarihi takvimde yer alır. Bugüne denk gelen veya tarihi geçen dozlar işaretlenir. Takvime tarih girilmemiş aşılar geçmişte görüntülenir.
- **Yönetim → Aşı kayıtları** ekranında Admin, hayvanı sahibinin e-postasıyla birlikte bulup aşı kaydı ekleyebilir, düzenleyebilir veya silebilir. Üye kendi hayvanının aşı kayıtlarını görüntüleyebilir. Hayvan işlemlerinin tamamında oturumdaki üyenin sahipliği veritabanında denetlenir.
- Sağlık kartında fotoğraf, alerjiler, düzenli ilaçlar, son muayene ve en yakın gelecek aşı dozu görünür. Üye fotoğrafı yükleyebilir, değiştirebilir veya kaldırabilir. JPEG, PNG ve WebP dosyalarında üst sınır 2 MB’dır.

## Randevu ve onay

**Ziyaret planım** kartı üyenin hesabına bağlı kişisel hatırlatmayı gösterir. Klinik randevusu almak için **Randevularım → Randevu al** ekranından talep gönderilir.

1. Yönetici, **Çalışma programı** ekranında hekimi ve hizmet saatlerini tanımlar. **Veteriner hesabı oluştur** seçeneğiyle hekime giriş hesabı açar.
2. Üye, **Randevularım → Randevu al** ekranında kendi evcil hayvanını, hizmeti ve tarihi seçer. **Saatleri göster** düğmesinden sonra hekimi ve uygun başlangıç saatini seçip talebi gönderir.
3. Talep **Bekliyor** durumunda saklanır. Yönetici **Yönetim → Randevu yönetimi** ekranında tüm randevuları, veteriner kendi randevularını görür. Randevu ayrıntısından onay veya ret verilir.

Yönetim kartlarında hayvan sahibinin e-postası doğrudan görünür. **Günlük takvimi aç** seçeneği, randevuları hekim ve tarih bazında başlangıç, bitiş ve süreleriyle listeler. Randevu ayrıntısındaki zaman çizelgesi talep, karar ve tamamlanma zamanlarını gösterir. Eski kayıtlarda tutulmamış zamanlar açıkça belirtilir.

Randevu, hizmetin süresini ve ücretini kayıt anındaki değerleriyle saklar. Uygunluk hesabı kliniğin ve hekimin çalışma saatlerini, hizmetin tamamını ve hem hekimin hem de seçilen hayvanın bekleyen, onaylanmış veya tamamlanmış randevularını dikkate alır. Örneğin 09.00–09.30 arasındaki bir muayene 09.20’de başlayan bir aşıya engel olur. Bir randevunun bitişinde başlayan uygun bir saat kullanılabilir. Reddedilen talep saati serbest bırakır.

Üye gelecekteki bekleyen taleplerini düzenleyebilir veya silebilir. Yönetici, **Düzenle** ile tamamlanmamış bir randevunun hizmetini, veterinerini, tarihini, saatini veya aynı üyeye ait evcil hayvanı değiştirebilir. Uygunluk kaydetme sırasında tekrar kontrol edilir. Yönetici **Sil** işlemini onayladığında randevu, varsa muayene kaydı ve uygulama içi bildirimleri kaldırılır.

![Yönetici panelinde farklı randevu durumları ve yönetim düğmeleri](docs/ekran-goruntuleri/randevu-yonetimi.png)

![Veterinerin gün bazında randevu saatlerini ve süreleri gösteren takvim](docs/ekran-goruntuleri/hekim-takvimi.png)

## Randevu öncesi hazırlık

Yönetici ve randevuya atanmış veteriner, henüz başlamamış bekleyen veya onaylı randevunun ayrıntılarından **Randevu öncesi hazırlık notu** yazabilir. Notu güncellemek için metni düzenleyip kaydeder, kaldırmak için alanı boş bırakıp kaydeder. Hayvan sahibi notu **Randevularım → Hazırlık notunu gör** bağlantısıyla açar. Hazırlık ve muayene notları ayrı alanlarda saklanır.

Yönetici ve veteriner hazırlık maddeleri ekleyip kaldırabilir. Üye, hazırladığı maddeleri kendi ekranında işaretler. Randevu başlamadan önce bu işaretler değiştirilebilir.

![Üye randevu ayrıntısında zaman çizelgesi, hazırlık notu ve işaretlenmiş madde](docs/ekran-goruntuleri/uye-randevu-hazirlik.png)

## Muayene notu ve bildirimler

Yönetici veya randevuya atanmış veteriner, onaylı bir randevunun kartındaki **Tamamla** bağlantısıyla ilgili formu açar. Veteriner muayene notunu girip **Tamamlandı olarak işaretle** düğmesine basar. Yönetici notu isteğe bağlı girebilir. Eksik bir muayene notu sonradan ilgili veteriner tarafından eklenebilir.

![Veteriner hesabında muayene notu ve randevuyu tamamlama formu](docs/ekran-goruntuleri/veteriner-muayene.png)

Randevu onaylandığında, reddedildiğinde veya tamamlandığında hayvan sahibinin **Bildirimler** ekranında o işlem için ayrı bir uygulama içi bildirim oluşur. Üst menüde okunmamış bildirim sayısı görünür. Bildirim üzerinden randevu açıldığında ilgili bildirim okundu olarak işaretlenir. Üye kendi hayvanının sağlık kayıtlarında da tamamlanan randevuların tarihini, hizmetini, hekimini ve muayene notunu görebilir.

Onaylı randevular son 24 saat içinde, aşı dozları ise tarihlerinden en çok 7 gün önce **Yaklaşan hatırlatmalar** bölümüne girer. Hatırlatma, ilgili randevuya veya sağlık kayıtlarındaki ilgili doza doğrudan götürür.

![Üye bildirimlerinde yaklaşan aşı dozu ve randevu durum güncellemeleri](docs/ekran-goruntuleri/uye-bildirimleri.png)

![Üye hesabında Pamuk'un muayene geçmişi, aşıları ve sonraki doz tarihi](docs/ekran-goruntuleri/uye-saglik-kayitlari.png)

## Pati Asistanı

Pati Asistanı, üyeye ait hayvanın kayıtlı yaşı, türü, ırkı, ağırlığı ve son muayenesi hakkında yanıt verir. Beslenme, diş bakımı, hareket, tüy bakımı, aşılar ve parazitlerden korunma gibi genel konularda uygulama içindeki kaynaklı yanıtları kullanır. Hastalık belirtisi veya acil durum bildirildiğinde kullanıcıyı veteriner değerlendirmesine yönlendirir. [WSAVA bakım rehberi](https://wsava.org/wp-content/uploads/2025/05/Principles-of-Wellness-FINAL.pdf) · [Veteriner değerlendirmesi gerektiren belirtiler](https://www.merckvetmanual.com/multimedia/table/when-to-see-a-veterinarian)

Üye panelinin sağ altındaki **Pati Asistanı** sohbetine “Pamuk’un sonraki aşısı ne zaman?” veya “Pamuk’un aşı geçmişini göster” yazılabilir. Asistan, oturumdaki üyeye ait hayvanı bulur ve uygulama içindeki MCP istemcisiyle `asi_takvimi` aracını çağırır. Birden fazla eşleşme varsa üyenin hayvanlarından birini seçmesini ister. Türkçe aşı soruları uygulama içinde yorumlanır. [MCP SDK bellek içi bağlantı örneği](https://csharp.sdk.modelcontextprotocol.io/v2/concepts/transports/transports.html#in-memory-transport)

“Yarın genel muayene için uygun saat var mı?” veya “Haftaya pazartesi Pamuk için aşı randevusu var mı?” gibi sorular `uygun_saatler` aracını çağırır. Sohbet **bugün**, **yarın**, **haftaya pazartesi** ve **21.12.2026** gibi tarihleri İstanbul saatine göre yorumlar. Üye evcil hayvanı, veterineri ve saati görüp **Onayla ve talep gönder** düğmesine bastığında `randevu_olustur` aracı randevuyu **Bekliyor** durumunda kaydeder. Saatin uygunluğu kaydetme sırasında yeniden kontrol edilir.

“Pamuk’un randevusuna ne getirmeliyim?” sorusu yaklaşan randevunun kayıtlı hazırlık notunu, maddelerini ve **Randevuyu aç** bağlantısını gösterir.

![Pati Asistanı’nın hazırlık notunu ve ilgili randevu bağlantısını gösteren sohbeti](docs/ekran-goruntuleri/pati-asistani.png)

**Aşı takvimi** ve **Randevu al** bölümlerindeki hızlı işlemler de kullanılabilir. Harici bir MCP istemcisi için gerekli adres ve erişim anahtarı üst menüdeki **Hesap ayarları → MCP bağlantı ayarları** ekranındadır.

## MCP sunucusu

Uygulama `/mcp` adresinde Streamable HTTP üzerinden üç araç sunar. Araçlar hizmet, çalışma takvimi, hasta takibi ve randevu servislerini web panelleriyle paylaşır. [Resmî ASP.NET Core MCP SDK’sı](https://www.nuget.org/packages/ModelContextProtocol.AspNetCore/2.4.1)

| Araç | Parametreler | Sonuç |
| --- | --- | --- |
| `uygun_saatler` | `hizmetId`, `tarih`, isteğe bağlı `evcilHayvanId` | Seçilen hizmet için uygun hekimleri ve başlangıç saatlerini listeler. Hayvan seçilirse onun çakışan randevuları da hesaba katılır. |
| `asi_takvimi` | `hayvanAdi`, isteğe bağlı `evcilHayvanId` | Üyenin kendi hayvanının aşı geçmişini ve sonraki doz tarihlerini getirir. Aynı adlı hayvanlar kimlik numarasıyla seçilebilir. |
| `randevu_olustur` | `evcilHayvanId`, `hizmetId`, `veterinerId`, `tarih`, `saat` | Uygun bir talebi **Bekliyor** durumunda kaydeder. Çakışma varsa işlem nedenini döndürür. |

Tarih `yyyy-MM-dd`, saat `HH:mm` biçiminde ve İstanbul saatine göre gönderilir.

### Bir istemciyle bağlanma

1. Bir üye hesabıyla oturum açın ve **Hesap ayarları → MCP bağlantı ayarları** üzerinden anahtar oluşturun. Anahtar oluşturulduğunda bir kez gösterilir ve yedi gün geçerlidir. Üye anahtarı yenileyebilir veya iptal edebilir.
2. MCP Inspector veya özel HTTP başlığı ayarlanabilen bir MCP istemcisinde **Streamable HTTP** seçin. Uygulamadaki **Adresi kopyala** düğmesiyle sunucu adresini, **Authorization değerini kopyala** düğmesiyle `Bearer <anahtar>` değerini alın. Bu değeri istemcideki `Authorization` başlığına yapıştırın. Yerel makine dışındaki bağlantılarda HTTPS kullanın. [MCP Inspector](https://github.com/modelcontextprotocol/inspector)
3. `tools/list` ile araçları görün. Örneğin üye hesabında **Pamuk** adlı bir kayıt varsa `asi_takvimi` aracına `{"hayvanAdi":"Pamuk"}` gönderin. Saat sorgulamak için yönetim panelinde hizmete atanmış bir hekimin çalışma programı bulunmalıdır.

Anahtarın SHA-256 özeti veritabanında saklanır. MCP uç noktası geçerli bir üye anahtarı ister ve hayvan kayıtlarına anahtarın sahibi üzerinden erişir. Uygulama farklı bir alan adında çalıştırılacaksa sunucunun `AllowedHosts` ayarına o alan adı eklenir.

### MCP Inspector sonuçları

`asi_takvimi` çağrısı Pamuk’un aşı geçmişini ve sonraki doz tarihini döndürür. Örnek girdi `{"hayvanAdi":"Pamuk"}`.

![MCP Inspector’da başarılı aşı takvimi çağrısı ve üç aracın listesi](docs/ekran-goruntuleri/mcp-asi-takvimi.png)

`uygun_saatler` çağrısı seçilen hizmet ve tarih için uygun hekimi ve saatleri döndürür. Görseldeki örnek girdi `{"hizmetId":1,"tarih":"2026-12-21"}`. Kendi denemende kliniğin açık olduğu ileri tarihli bir gün seç.

![MCP Inspector’da uygun veteriner ve saatlerin listelendiği sonuç](docs/ekran-goruntuleri/mcp-uygun-saatler.png)

`randevu_olustur` çağrısı seçilen saat için yeni randevu kimliğini ve **Bekliyor** durumunu döndürür. Görseldeki araç çağrısının girdisi aşağıdadır. Kimlikleri ve saati kendi test hesabındaki kayıtlar ve uygun saatler sonucuna göre seç.

```json
{"evcilHayvanId":1,"hizmetId":1,"veterinerId":1,"tarih":"2026-12-21","saat":"09:00"}
```

![MCP Inspector’da Bekliyor durumunda oluşturulan randevu](docs/ekran-goruntuleri/mcp-randevu-olustur.png)

## Doğrulama

- Temiz bir Git arşivi .NET 10 ile derlendi. Uygulama boş klasörde SQLite dosyasını oluşturdu ve 11 migration’ı uyguladı. Ders yönetici girişi ve yeni üye kaydı çalıştı.
- Hizmet, veteriner, evcil hayvan, aşı ve randevu işlemleri, süreye bağlı çakışmalar ve iki kullanıcının aynı saati istemesi kontrol edildi.
- Üye ve hekim hesaplarının yetki kapsamı, bildirimlerin doğru üyeye ulaşması, hazırlık listesi ve muayene geçmişi test edildi.
- REST uçlarının filtre, DTO ve durum kodları doğrulandı. Üç MCP aracı Inspector’dan çağrıldı. Aynı saat tekrar istendiğinde çakışma döndü ve yetkisiz kayıt erişimi engellendi.
