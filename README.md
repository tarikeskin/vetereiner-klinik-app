# Pati Randevu — Veteriner Kliniği Randevu ve Hasta Takip Sistemi

- Öğrenci numarası ve ad soyad — Eklenecek
- Ders grubu — Eklenecek
- GitHub deposu — [vetereiner-klinik-app](https://github.com/tarikeskin/vetereiner-klinik-app)

Pati Randevu, klinik hizmetlerini ve hekimlerin çalışma saatlerini gösterir. Üyeler evcil hayvanlarını kaydedebilir, aşı ve muayene geçmişlerini izleyebilir ve uygun saatlere randevu alabilir. Yönetim paneli hizmetleri, hekim programlarını, aşı kayıtlarını ve randevu taleplerini yönetir. Hesaplar ve klinik kayıtları SQLite'ta saklanır.

## Yerelde çalıştırma

.NET 10 SDK ile proje dizininde çalıştırın.

```powershell
dotnet restore
dotnet run --launch-profile http
```

[Uygulamayı açın](http://localhost:5192). İlk açılışta EF Core migration çalışır, klinik.db oluşur ve üç örnek hizmet eklenir. Giriş ekranından e-posta ve parolanızla oturum açın veya **Yeni hesap oluştur** bağlantısıyla üye olun. Oturum açınca rolünüze ait panel açılır.

### Ders sunumu için yönetici hesabı

İlk kurulumda, uygulamayı başlatacağınız PowerShell oturumunda aşağıdaki değerleri ayarlayın. E-posta adresinde kendi öğrenci numaranızı kullanın.

```powershell
$env:Admin__Email = 'ogrencinumarasi@sakarya.edu.tr'
$env:Admin__Parola = 'sau'
dotnet run --launch-profile http
```

Bu kurulum Development ortamında çalışır. Hesap veritabanına kaydedildikten sonra sonraki açılışlarda bu değişkenler gerekmez. **Yönetim** bağlantısı yöneticiye hizmet, çalışma saati ve aşı yönetimi ekranlarını açar. Normal kayıt işlemi **Üye** rolü verir ve **Üye paneli** ekranını açar.

## Veri modeli

```mermaid
erDiagram
    AspNetUsers ||--o{ AspNetUserRoles : alir
    AspNetRoles ||--o{ AspNetUserRoles : kapsar
    AspNetUsers ||--o{ EvcilHayvanlar : kaydeder
    AspNetUsers ||--o| ZiyaretPlanlari : saklar
    Hizmetler ||--o{ ZiyaretPlanlari : secilir
    EvcilHayvanlar ||--o{ AsiKayitlari : icerir
    AspNetUsers o|--o| Veterinerler : hekim_hesabi
    Veterinerler ||--o{ HizmetSaatleri : gorev_alir
    Hizmetler ||--o{ HizmetSaatleri : sunulur
    EvcilHayvanlar ||--o{ Randevular : randevu_alir
    Veterinerler ||--o{ Randevular : muayene_eder
    Hizmetler ||--o{ Randevular : secilir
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
        string MuayeneNotu
        datetime TamamlanmaZamani
    }
    EvcilHayvanlar {
        int Id PK
        string SahipId FK
        string Ad
        string Tur
        string Irk
        date DogumTarihi
        decimal Kilo
    }
    AsiKayitlari {
        int Id PK
        int EvcilHayvanId FK
        string Ad
        date UygulamaTarihi
        date SonrakiDozTarihi
    }
    KlinikGunleri {
        int Gun PK
        time Acilis
        time Kapanis
    }
    Hizmetler {
        int Id PK
        string Ad
        string Aciklama
        int SureDakika
        decimal Ucret
    }
```

Identity kullanıcıları, parolaların özetlerini ve rol üyeliklerini yönetir. Başlangıçta Admin, Veteriner ve Üye rolleri oluşturulur. Hizmet kataloğu bağımsız bir tablodur. Migration araçları için önce `dotnet tool restore` çalıştırın.

## REST API

`GET /api/hizmetler`, oturum açmış kullanıcıya kayıtlı hizmetlerin DTO listesini döndürür. İsteğe bağlı `enFazlaDakika` parametresi süreyi LINQ ile veritabanında filtreler. Kabul edilen aralık 1–1440 dakikadır. Geçersiz parametre HTTP 400, boş sonuç HTTP 200 ve boş liste döndürür.

Örnek istek — `GET /api/hizmetler?enFazlaDakika=20`

Başlangıç verisiyle yanıt:

```json
[{"id":2,"ad":"Aşı","aciklama":"Aşı uygulaması ve sonraki dozun planlanması.","sureDakika":20,"ucret":700}]
```

## Klinik ve hekim programı

**Yönetim → Klinik saatleri ve hekim programlarını yönet** ekranında haftanın her günü için açılış, kapanış veya kapalı gün seçilir. Başlangıç programı hafta içi 09.00–18.00, hafta sonu kapalıdır. Yönetici, hekimi adı ve uzmanlığıyla ekler. Hekimin adına tıklayarak her hizmet için bir veya daha fazla haftalık saat aralığı tanımlayabilir. Örneğin öğle arası için aynı güne iki ayrı aralık girilebilir.

Ana sayfadaki **Çalışma saatleri** bağlantısı ve hizmet detay sayfaları, tarih ve hizmet seçimine göre hekimleri ve başlangıç saatlerini gösterir. Hesaplama İstanbul saatini, klinik programını ve hizmetin tam süresini kullanır. Örneğin 10.00–11.10 aralığında 30 dakikalık bir hizmet için 10.00 ve 10.30 listelenir. Hekimin aynı zaman aralığında verebildiği farklı hizmetler alternatif olarak tanımlanabilir.

## Evcil hayvan ve aşı takibi

- **Üye paneli** üzerinden üyeler birden fazla evcil hayvan ekleyebilir. Ad, tür, ırk, doğum tarihi ve kilogram cinsinden ağırlık kaydedilir. Üyeler kendi hayvanlarının bilgilerini düzenleyebilir. Randevu kaydı olmayan hayvan, onay ekranından aşı geçmişiyle birlikte silinebilir.
- Hayvanın **Sağlık kayıtlarını aç** bağlantısı aşı geçmişini, sonraki dozları ve muayene geçmişini gösterir. Her aşı için en son uygulamanın sonraki doz tarihi takvimde yer alır. Bugüne denk gelen veya tarihi geçen dozlar işaretlenir. Takvime tarih girilmemiş aşılar geçmişte görüntülenir.
- **Yönetim → Aşı kayıtlarını yönet** ekranında Admin, hayvanı sahibinin e-postasıyla birlikte bulup aşı kaydı ekleyebilir, düzenleyebilir veya silebilir. Üye kendi hayvanının aşı kayıtlarını görüntüleyebilir. Hayvan işlemlerinin tamamında oturumdaki üyenin sahipliği veritabanında denetlenir.

## Randevu ve onay

**Ziyaret planım** kartı üyenin hesabına bağlı kişisel hatırlatmayı gösterir. Klinik randevusu almak için **Randevularım → Randevu al** ekranından talep gönderilir.

1. Yönetici, **Klinik saatleri ve hekim programlarını yönet** ekranında hekimi ve hizmet saatlerini tanımlar. **Veteriner hesabı oluştur** seçeneğiyle hekime giriş hesabı açar.
2. Üye, **Randevularım → Randevu al** ekranında kendi evcil hayvanını, hizmeti ve tarihi seçer. **Saatleri göster** düğmesinden sonra hekimi ve uygun başlangıç saatini seçip talebi gönderir.
3. Talep **Bekliyor** durumunda saklanır. Yönetici **Randevu taleplerini yönet** ekranında tüm talepleri, veteriner **Randevu yönetimi** ekranında kendisine atanan talepleri görür. Randevu ayrıntısından onay veya ret verilir.

Randevu, hizmetin süresini ve ücretini kayıt anındaki değerleriyle saklar. Uygunluk hesabı kliniğin ve hekimin çalışma saatlerini, hizmetin tamamını ve hem hekimin hem de seçilen hayvanın bekleyen, onaylanmış veya tamamlanmış randevularını dikkate alır. Örneğin 09.00–09.30 arasındaki bir muayene 09.20’de başlayan bir aşıya engel olur. Bir randevunun bitişinde başlayan uygun bir saat kullanılabilir. Reddedilen talep saati serbest bırakır.

Üye gelecekteki bekleyen taleplerini düzenleyebilir veya silebilir. Çakışma kontrolü kayıt ve onay sırasında tekrar yapılır. Mevcut randevuların geçmişi, ilişkili hekim, hizmet ve hayvan kayıtlarıyla korunur.

## Muayene notu ve geçmişi

Veteriner, **Randevu yönetimi** ekranında kendisine atanmış onaylı bir randevuyu açar. Muayene notunu girip **Tamamlandı olarak işaretle** düğmesine basar. Uygulama notu, tamamlanma zamanını ve **Tamamlandı** durumunu tek işlemde kaydeder.

Üye, kendi hayvanının ayrıntı sayfasındaki **Muayene geçmişi** bölümünde tamamlanan randevuların tarihini, hizmetini, hekimini ve muayene notunu görür.

## Geliştirmesi süren ödev maddeleri

MCP araçları mevcut servis katmanını kullanacaktır. Teslim raporuna uygulama ve MCP istemcisi ekran görüntüleri eklenecektir.
