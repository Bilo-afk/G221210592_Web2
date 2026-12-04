# Veteriner Kliniği Randevu ve Hasta Takip Sistemi

- **Öğrenci Numarası:** G221210592
- **Adı Soyadı:** Belal Alhamid
- **Ders Grubu:** _(eklenecek)_
- **GitHub:** https://github.com/Bilo-afk/G221210592_Web2

## Proje Hakkında

Bu proje, Sakarya Üniversitesi Web Programlama dersi kapsamında ASP.NET Core MVC (.NET 10) ile geliştirilen bir **Veteriner Kliniği Randevu ve Hasta Takip Sistemi**dir.

Sistemde:
- Klinik hizmetleri (muayene, aşı, kısırlaştırma, diş temizliği vb.), süre ve ücretleri tanımlanır.
- Veteriner hekimler, uzmanlık alanları ve müsaitlik saatleri yönetilir.
- Hayvan sahipleri üye olup birden fazla evcil hayvan kaydedebilir, aşı geçmişini takip edebilir.
- Randevular çakışma kontrolü ile alınır ve "Bekliyor" durumunda oluşturulup onaylanır/reddedilir.
- REST API (LINQ, DTO) ile raporlama yapılır.
- MCP (Model Context Protocol) sunucusu ile yapay zekâ asistanları uygulamanın işlevlerini araç olarak çağırabilir.

## Kullanılan Teknolojiler

- ASP.NET Core MVC (.NET 10), C#
- Entity Framework Core (Code First, Migration), SQLite, LINQ
- ASP.NET Core Identity (Admin, Veteriner, Üye rolleri)
- ModelContextProtocol.AspNetCore
- Bootstrap 5, HTML5, CSS3, JavaScript, jQuery

## Kurulum

```bash
cd VetKlinik
dotnet restore
dotnet run
```

## Rapor

_(Veritabanı modeli, ekran görüntüleri, REST API uçları ve MCP araçları proje ilerledikçe eklenecektir.)_
