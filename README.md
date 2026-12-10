# Pati Randevu — Veteriner Kliniği Randevu ve Hasta Takip Sistemi

- **Öğrenci numarası ve ad soyad:** Eklenecek
- **Ders grubu:** Eklenecek
- **GitHub deposu:** Eklenecek

Pati Randevu, bir veteriner kliniğinde hayvan sahiplerinin evcil hayvanlarını kaydedip randevu alabilmesi ve veteriner hekimlerin muayene notlarıyla aşı kayıtlarını tutabilmesi için geliştirilen bir ASP.NET Core MVC projesidir.

## Yerelde çalıştırma

.NET 10 SDK kuruluyken depo kökünde çalıştırın:

```powershell
dotnet run --launch-profile http
```

Terminalde yazan `http://localhost:...` adresini tarayıcıda açın.

## İlk aşama

- `Controllers/HomeController.cs`, ana sayfa isteğini karşılar.
- `Views/Home/Index.cshtml`, Razor ile ana sayfayı oluşturur.
- `Views/Shared/_Layout.cshtml`, Bootstrap ve ortak sayfa düzenini yükler.
- `wwwroot/css/site.css`, projeye özgü görsel stilleri içerir.

## Geliştirme sırası

1. EF Core Code First, SQLite ve ASP.NET Core Identity kurulumu. Admin, Veteriner ve Üye rollerinin tanımlanması.
2. Klinik saatleri, hizmetler, veteriner uzmanlıkları ve hekim müsaitliği.
3. Üyelik, evcil hayvan yönetimi ve aşı kayıtları.
4. Hizmet süresini hesaba katan randevu kontrolü, onay ve ret işlemleri, muayene notları.
5. LINQ ile filtreleme yapan REST API ve DTO'lar.
6. MVC ve REST API ile aynı iş kurallarını kullanan yetkilendirilmiş MCP araçları. Uygun saatleri ve aşı takvimini okuma, randevu oluşturma.

Proje tamamlandığında bu dosyaya ER diyagramı, uygulama ekran görüntüleri, bir REST API istek ve yanıt örneği ve MCP istemcisinde araç çağrılarının ekran görüntüleri eklenecektir.
