# Veteriner Kliniği Randevu ve Hasta Takip Sistemi

- **Öğrenci Numarası:** G221210592
- **Adı Soyadı:** Belal Alhamid
- **Ders Grubu:** A
- **GitHub:** https://github.com/Bilo-afk/G221210592_Web2

## Proje Hakkında

Sakarya Üniversitesi Web Programlama dersi kapsamında ASP.NET Core MVC (.NET 10) ile geliştirilen
**Veteriner Kliniği Randevu ve Hasta Takip Sistemi**.

- Klinik **hizmetleri** (muayene, aşı, kısırlaştırma, diş temizliği vb.) **süre** ve **ücret** bilgisiyle tanımlanır.
- **Veteriner hekimler**, uzmanlık alanları, verdikleri hizmetler ve haftalık **çalışma saatleri (müsaitlik)** yönetilir.
- **Üyeler** (hayvan sahipleri) birden fazla **evcil hayvan** kaydeder; her hayvanın **aşı geçmişi** ve muayene geçmişi tutulur.
  Hayvana isteğe bağlı **fotoğraf** yüklenebilir.
- **Randevu** alınırken veterinerin mesai saatleri ve **çakışma kontrolü** yapılır; randevu **"Bekliyor"** durumunda oluşur,
  veteriner/admin tarafından **onaylanır** veya **reddedilir**.
- **REST API** (LINQ sorguları, DTO) ile raporlama yapılır; rapor ekranı bu API'yi jQuery + Chart.js ile kullanır.
- **MCP sunucusu** sayesinde yapay zekâ asistanları (Claude vb.) uygulamanın işlevlerini araç olarak çağırabilir.

## Kullanılan Teknolojiler

| Alan | Teknoloji |
|---|---|
| Sunucu | ASP.NET Core MVC (.NET 10), C# |
| Veritabanı | Entity Framework Core 10 (Code First + Migration), SQLite, LINQ |
| Kimlik | ASP.NET Core Identity — roller: **Admin**, **Veteriner**, **Uye** |
| Arayüz | Bootstrap 5, Bootstrap Icons, HTML5, CSS3, JavaScript, jQuery, jQuery Validation |
| Grafik | Chart.js |
| Yapay zekâ | ModelContextProtocol.AspNetCore (MCP sunucusu, HTTP) |

## Kurulum ve Çalıştırma

```bash
cd VetKlinik
dotnet restore
dotnet run
```

Uygulama `http://localhost:8080` adresinde açılır. İlk çalıştırmada veritabanı (`vetklinik.db`) migration ile
oluşturulur ve örnek verilerle doldurulur. Migration komutları için yerel araç: `dotnet tool restore` → `dotnet ef ...`.

### Hazır hesaplar

| Rol | E-posta | Şifre |
|---|---|---|
| Admin | g221210592@sakarya.edu.tr | sau |
| Veteriner | ayse.yilmaz@vetklinik.com | vet123 |
| Veteriner | mehmet.demir@vetklinik.com | vet123 |
| Üye | uye@vetklinik.com | uye123 |

## Roller ve Yetkiler

| İşlem | Ziyaretçi | Üye | Veteriner | Admin |
|---|:-:|:-:|:-:|:-:|
| Hizmet ve veterinerleri görme | ✓ | ✓ | ✓ | ✓ |
| Hizmet / veteriner / çalışma saati yönetimi | | | | ✓ |
| Kendi hayvanlarını ekleme, düzenleme | | ✓ | | ✓ (tümü) |
| Aşı kaydı ekleme | | ✓ (kendi) | ✓ | ✓ |
| Randevu alma | | ✓ | | ✓ |
| Randevu onaylama / reddetme / tamamlama | | | ✓ (kendi) | ✓ |
| Randevu iptali | | ✓ (başlamadan önce) | ✓ | ✓ |
| Randevu düzenleme (tarih, saat, veteriner, hizmet, not) | | ✓ (kendi, başlamadan önce) | | ✓ |
| Randevu kalıcı silme | | | | ✓ |
| Tamamlanan randevuya muayene notu girme | | (okur) | ✓ (kendi) | ✓ |
| Raporlar ve rapor API'si | | | | ✓ |
| Yönetim paneli (`/Admin`), kullanıcı listesi | | | | ✓ |
| Yeni yönetici / veteriner hekim hesabı açma | | | | ✓ |

## Veritabanı Modeli

ER diyagramı (GitHub üzerinde Mermaid ile çizilir):

```mermaid
erDiagram
    KULLANICI ||--o{ HAYVAN : "sahibidir"
    KULLANICI |o--o| VETERINER : "giriş hesabı"
    HAYVAN ||--o{ RANDEVU : "alır"
    HAYVAN ||--o{ ASI_KAYDI : "aşı geçmişi"
    VETERINER ||--o{ RANDEVU : "muayene eder"
    VETERINER |o--o{ ASI_KAYDI : "uygular"
    VETERINER ||--o{ CALISMA_SAATI : "mesai"
    VETERINER }o--o{ HIZMET : "verir (VeterinerHizmetleri)"
    HIZMET ||--o{ RANDEVU : "için"

    KULLANICI {
        string Id PK
        string Ad
        string Soyad
        string Email
        datetime KayitTarihi
        string McpAnahtarHash "SHA-256, benzersiz"
    }
    HAYVAN {
        int Id PK
        string Ad
        string Tur
        string Irk
        enum Cinsiyet
        date DogumTarihi
        double Kilo
        string FotoYolu "isteğe bağlı"
        string SahipId FK
    }
    VETERINER {
        int Id PK
        string Ad
        string Soyad
        string UzmanlikAlani
        string Telefon
        string Email
        string KullaniciId FK "benzersiz"
        bool Aktif
    }
    HIZMET {
        int Id PK
        string Ad
        int SureDakika
        decimal Ucret
        bool Aktif
    }
    CALISMA_SAATI {
        int Id PK
        int VeterinerId FK
        enum Gun
        time BaslangicSaati
        time BitisSaati
    }
    RANDEVU {
        int Id PK
        int HayvanId FK
        int VeterinerId FK
        int HizmetId FK
        datetime BaslangicZamani
        datetime BitisZamani
        decimal Ucret
        enum Durum
        string Notlar
        string MuayeneNotu
    }
    ASI_KAYDI {
        int Id PK
        int HayvanId FK
        string AsiAdi
        date UygulamaTarihi
        date SonrakiDozTarihi
        int VeterinerId FK "isteğe bağlı"
    }
```

Metin özeti:

```
Kullanici (IdentityUser) 1 ──< Hayvan 1 ──< AsiKaydi >── 0..1 Veteriner
                                  │
                                  └──< Randevu >── 1 Veteriner
                                          │
                                          └── 1 Hizmet

Veteriner >──< Hizmet          (çoka-çok: VeterinerHizmetleri)
Veteriner 1 ──< CalismaSaati   (gün + başlangıç/bitiş saati)
Veteriner 0..1 ── 1 Kullanici  (Veteriner rolündeki giriş hesabı)
```

| Tablo | Önemli alanlar |
|---|---|
| Hizmetler | Ad, Aciklama, SureDakika, Ucret, Aktif |
| Veterinerler | Ad, Soyad, UzmanlikAlani, Telefon, Email, KullaniciId, Aktif |
| CalismaSaatleri | VeterinerId, Gun, BaslangicSaati, BitisSaati |
| Hayvanlar | Ad, Tur, Irk, Cinsiyet, DogumTarihi, Kilo, Notlar, FotoYolu, SahipId |
| AsiKayitlari | HayvanId, AsiAdi, UygulamaTarihi, SonrakiDozTarihi, VeterinerId |
| Randevular | HayvanId, VeterinerId, HizmetId, BaslangicZamani, BitisZamani, Ucret, Durum, Notlar, MuayeneNotu, MuayeneNotuTarihi |
| AspNetUsers (Kullanici) | Ad, Soyad, Email, KayitTarihi, McpAnahtarHash, McpAnahtarTarihi (+ Identity alanları) |

**Randevu durumları:** Bekliyor → Onaylandı → Tamamlandı; Bekliyor → Reddedildi; Bekliyor/Onaylandı → İptal Edildi.

**Çakışma kuralı:** İki randevu `A.Baslangic < B.Bitis && B.Baslangic < A.Bitis` ise çakışır. Aynı veterinerin ve aynı
hayvanın *Bekliyor/Onaylandı* durumundaki randevuları çakışamaz; randevu veterinerin o günkü çalışma saatleri içinde olmalıdır.
Kurallar `Services/RandevuServisi.cs` içinde tek yerde toplanmıştır (MVC, REST API ve MCP aynı servisi kullanır).

## REST API

Tüm uçlar JSON döndürür; entity yerine **DTO** (`Dtos/`) kullanılır, sorgular **LINQ** ile yazılmıştır.

| Metot | Uç nokta | Açıklama | Yetki |
|---|---|---|---|
| GET | `/api/hizmetler` | Aktif hizmetler | Herkes |
| GET | `/api/veterinerler?hizmetId=1` | Veterinerler (hizmete göre filtre) | Herkes |
| POST | `/api/randevular` | Randevu talebi oluşturur → **201 Created** + `Location` (örnek aşağıda) | Üye (kendi hayvanı), Admin |
| GET | `/api/randevular/{id}` | Tek randevu | Sahibi, randevunun veterineri, Admin |
| GET | `/api/veterinerler/{id}/musait-saatler?hizmetId=1&tarih=2026-12-10` | Boş randevu saatleri (isteğe bağlı `haricRandevuId`: düzenlenen randevunun kendi saati boş sayılır) | Herkes |
| GET | `/api/raporlar/ozet` | Genel sayılar, durum dağılımı, ciro | Admin |
| GET | `/api/raporlar/veteriner-performans?baslangic=&bitis=` | Veteriner bazında randevu ve ciro | Admin |
| GET | `/api/raporlar/hizmet-istatistik?baslangic=&bitis=` | Hizmet bazında talep ve ciro | Admin |
| GET | `/api/raporlar/aylik?yil=2026` | Aylık randevu sayısı ve ciro | Admin |
| GET | `/api/raporlar/tur-dagilimi` | Hayvan türlerine göre dağılım | Admin |
| GET | `/api/raporlar/yaklasan-asilar?gun=30` | Dozu yaklaşan/geciken aşılar | Admin |
| GET | `/api/raporlar/randevular?durum=&veterinerId=&baslangic=&bitis=` | Filtreli randevu listesi | Admin |

**Yanıt kodları:** `200` başarılı okuma, `201` oluşturuldu, `400` doğrulama hatası veya iş kuralı (çakışma, mesai dışı,
geçmiş tarih), `401` giriş yapılmamış, `403` yetkisiz (başkasının hayvanı, veteriner hesabı), `404` kayıt yok,
`415` JSON dışı gövde. Randevu uçları oturum çereziyle çalışır; giriş yaptıktan sonra tarayıcıdan denenebilir.

**Örnek — randevu oluşturma** (üye olarak giriş yaptıktan sonra, ör. tarayıcı konsolundan):

```js
await fetch('/api/randevular', {
  method: 'POST',
  headers: { 'Content-Type': 'application/json' },
  body: JSON.stringify({ hayvanId: 1, veterinerId: 1, hizmetId: 1, baslangic: '2026-12-16T09:30', notlar: 'API ile oluşturuldu' })
});
```

Yanıt: `201 Created`, `Location: /api/randevular/12`

```json
{
  "id": 12,
  "hayvan": "Pamuk",
  "tur": "Kedi",
  "sahip": "Ali Çelik",
  "veteriner": "Ayşe Yılmaz",
  "hizmet": "Genel Muayene",
  "baslangic": "2026-12-16T09:30:00",
  "bitis": "2026-12-16T10:00:00",
  "ucret": 500,
  "durum": "Bekliyor"
}
```

Aynı saate ikinci istek: `400 Bad Request`

```json
{ "hata": "Ayşe Yılmaz bu saatte dolu (09:30-10:00 arası başka bir randevusu var)." }
```

Eksik alan (`{"hayvanId": 1}`): `400 Bad Request` (ValidationProblem)

```json
{
  "title": "One or more validation errors occurred.",
  "status": 400,
  "errors": {
    "HizmetId": ["hizmetId zorunludur."],
    "VeterinerId": ["veterinerId zorunludur."],
    "Baslangic": ["baslangic zorunludur (ör. 2026-12-21T10:00)."]
  }
}
```

Başka bir üyenin hayvanı için: `403 Forbidden` → `{ "hata": "Yalnızca kendi hayvanınız için randevu oluşturabilirsiniz." }`

## MCP Sunucusu

Uç nokta: `POST http://localhost:8080/mcp` (Streamable HTTP, stateless). İstekler `X-Api-Key` başlığı
(veya `Authorization: Bearer <anahtar>`) ile korunur.

**Kişisel anahtar ve veri yetkisi:** Depoda paylaşılan bir anahtar yoktur. Her kullanıcı kendi anahtarını
**Hesabım → MCP Anahtarı** (`/Hesap/McpAnahtari`) sayfasından oluşturur; anahtar yalnızca bir kez gösterilir, veritabanında
sadece SHA-256 özeti tutulur ve yeniden oluşturulunca eskisi geçersiz olur. `/mcp` isteği anahtarın sahibi adına çalışır
(`Mcp/McpKimlik.cs`), araçlar da MVC sayfalarıyla aynı kurallarla yalnızca o kullanıcının verisini döndürür:

| Rol | `hayvan_bilgisi` | `randevulari_listele` | `randevu_olustur` | `randevu_durumu_guncelle` | `klinik_ozeti` |
|---|---|---|---|---|---|
| Üye | Kendi hayvanları | Kendi hayvanlarının randevuları | Yalnızca kendi hayvanı için | Yalnızca kendi randevusunu, başlamadan iptal | — |
| Veteriner | Tüm hastalar | Yalnızca kendi randevuları | — | Kendi randevuları | — |
| Admin | Tümü | Tümü | Tümü | Tümü | ✓ |

Hizmet, veteriner ve boş saat araçları (`hizmetleri_listele`, `veterinerleri_listele`, `musait_saatleri_getir`) herkese açık
bilgileri döndürür. Anahtarsız veya geçersiz anahtarla gelen istek **401** alır.

| Araç | Açıklama |
|---|---|
| `hizmetleri_listele` | Hizmetler, süre ve ücret |
| `veterinerleri_listele` | Veterinerler, hizmetleri ve çalışma saatleri |
| `musait_saatleri_getir` | Bir veterinerin bir gündeki boş saatleri |
| `hayvan_bilgisi` | Hayvan bilgisi, aşı geçmişi ve randevuları |
| `randevulari_listele` | Filtreli randevu listesi |
| `randevu_olustur` | Çakışma kontrolüyle randevu oluşturur (Bekliyor) |
| `randevu_durumu_guncelle` | Onayla / reddet / iptal / tamamla |
| `klinik_ozeti` | Günün özeti (bekleyen, bugünkü randevular, ciro) |

Örnek (curl):

```bash
curl -X POST http://localhost:8080/mcp \
  -H "Content-Type: application/json" -H "Accept: application/json, text/event-stream" \
  -H "X-Api-Key: <MCP anahtarınız>" \
  -d '{"jsonrpc":"2.0","id":1,"method":"tools/call","params":{"name":"klinik_ozeti","arguments":{}}}'
```

**MCP istemcisinden araç çağrısı (MCP Inspector):** Aynı `klinik_ozeti` aracı iki farklı kişisel anahtarla çağrıldı.
Üye anahtarıyla istek reddedilir, yönetici anahtarıyla klinik istatistikleri döner. Araçlar her kullanıcıya yalnızca
kendi yetkisindeki veriyi döndürür.

| Üye anahtarıyla | Yönetici anahtarıyla |
|---|---|
| ![MCP Inspector - üye anahtarı](docs/mcp-inspector-uye.jpg) | ![MCP Inspector - yönetici anahtarı](docs/mcp-inspector-admin.jpg) |

MCP Inspector ile denemek için: `npx @modelcontextprotocol/inspector` → Transport **Streamable HTTP**,
URL `http://localhost:8080/mcp`, **Settings → Custom Headers** içine `X-Api-Key: <MCP anahtarınız>` → Connect → **Tools**.

Claude Desktop / Claude Code gibi bir MCP istemcisine eklemek için:

```json
{
  "mcpServers": {
    "vetklinik": {
      "type": "http",
      "url": "http://localhost:8080/mcp",
      "headers": { "X-Api-Key": "<MCP anahtarınız>" }
    }
  }
}
```

## Ekran Görüntüleri

| | |
|---|---|
| ![Ana sayfa](docs/ana-sayfa.jpg) | ![Randevu al](docs/randevu-al.jpg) |
| ![Onay bekleyenler](docs/onay-bekleyenler.jpg) | ![Raporlar](docs/raporlar.jpg) |
| ![Hayvan detay](docs/hayvan-detay.jpg) | ![Veteriner detay](docs/veteriner-detay.jpg) |
| ![Hizmetler](docs/hizmetler.jpg) | ![Veterinerler](docs/veterinerler.jpg) |
| ![Ana sayfa hizmetler](docs/ana-sayfa-hizmetler.jpg) | ![Giriş](docs/giris.jpg) |
| ![Kayıt](docs/kayit.jpg) | ![Yönetim paneli](docs/admin-panel.jpg) |
| ![Kullanıcılar](docs/admin-kullanicilar.jpg) | ![Yönetici ekle](docs/admin-yonetici-ekle.jpg) |
| ![Randevu detayı (düzenle / iptal)](docs/randevu-detay.jpg) | ![Randevuyu düzenle](docs/randevu-duzenle.jpg) |
| ![Muayene notu](docs/muayene-notu.jpg) | ![Hayvan fotoğrafı yükleme](docs/hayvan-duzenle.jpg) |
| ![MCP anahtarı](docs/mcp-anahtari.jpg) | |

> Ekran görüntüleri veritabanının bir kopyasından alınmıştır; kopyada gerçek kişilere ait olabilecek ad, e-posta ve telefonlar
> kurgusal değerlerle değiştirilmiştir.

**Ana sayfa:** Üst bölümde (hero) yedi evcil hayvan fotoğrafından oluşan, üst üste duran ve birkaç saniyede bir
kendiliğinden dönen bir fotoğraf destesi bulunur (tıklanınca sıradakine geçer, fare üzerindeyken durur).
Kliniğin çalışma günleri/saatleri, hekim ve hizmet sayısı ile "Bugün X hekim mesaide" bilgisi
veritabanındaki çalışma saatlerinden hesaplanır. Animasyonlar `wwwroot/js/hero-deste.js` ve `site.css` içindedir;
işletim sisteminde "hareketi azalt" ayarı açıksa kartlar yalnızca yumuşak geçişle değişir.

**Hizmet kartları:** Her hizmet kartının üstünde hizmete uygun gerçek bir hayvan fotoğrafı ve simgesi bulunur
(aşı, diş temizliği, muayene, kan tahlili, kısırlaştırma, tırnak kesimi). Fotoğraf ve simge hizmet adına göre
`EnumExtensions.HizmetGorseli` / `HizmetIkonu` ile seçilir; eşleşmeyen yeni hizmetler için genel bir fotoğraf kullanılır
(`wwwroot/img/hizmet/`). Hizmet süresi fotoğrafın üzerinde etiket olarak, simge fotoğrafın alt kenarına binen
beyaz bir kutuda gösterilir.

**Kart animasyonları:** Sayfa aşağı kaydırıldıkça kartlar (hizmet, veteriner, hayvan, randevu ve ana sayfa kartları)
aşağıdan sırayla belirir (`wwwroot/js/site.js`, IntersectionObserver). Fare kartın üzerine gelince kart yükselir,
simge hafifçe zıplar; hizmet kartlarında ayrıca fotoğraf yakınlaşır ve üzerinden bir ışık geçer.
Ana sayfadaki kartlarda ve düğmelerde bu fare (hover) hareketleri bilinçli olarak kullanılmaz; düğmelerde yalnızca
renk değişir. Sayfa kaydırıldığında üst menünün altında ince bir gölge belirir.

**Giriş / kayıt sayfaları:** Sol paneldeki arka plan gerçek bir kedi fotoğrafıdır; metnin okunması için üzerine
koyu yeşil bir örtü uygulanır (`Views/Hesap/_AuthYanPanel.cshtml`, `site.css`).

**Hayvan fotoğrafı yükleme:** Hayvan ekleme/düzenleme formunda isteğe bağlı fotoğraf yüklenebilir (JPG, PNG veya WEBP,
en fazla 2 MB). Seçilen fotoğraf kaydetmeden önce önizlenir. Sunucuda `Services/FotografServisi.cs` boyutu, uzantıyı ve
dosyanın ilk baytlarını (gerçekten JPEG/PNG/WEBP mi) kontrol eder; uzantısı değiştirilmiş dosyalar reddedilir. Dosya,
kullanıcının verdiği ad yerine rastgele bir adla `wwwroot/uploads/hayvanlar/` klasörüne kaydedilir (klasör `.gitignore`'da)
ve yolu `Hayvan.FotoYolu` alanında tutulur. Yeni fotoğraf yüklenince, fotoğraf kaldırılınca veya hayvan silinince eski dosya
da silinir. Yüklenen fotoğraf hayvanın göründüğü her yerde (kartlar, detay, randevu ve aşı listeleri, yönetim paneli) kullanılır.

**Hayvan fotoğrafları:** Fotoğraf yüklenmemiş kedi ve köpek kayıtlarında emoji yerine temsili bir fotoğraf gösterilir (hayvan kartları,
hayvan detayı, randevu alma ve randevu detayı); aynı türdeki hayvanlar Id'ye göre farklı fotoğraf alır
(`EnumExtensions.TurGorseli`, `Views/Shared/_HayvanAvatar.cshtml`). Diğer türlerde emoji kullanılmaya devam eder.
"Randevu Al" ve "Veterinerler" sayfa başlıklarının yanında küçük bir fotoğraf şeridi, boş liste ve hata sayfalarında ise
simge yerine yuvarlak bir fotoğraf bulunur.

**Yönetim paneli:** Admin giriş yaptığında doğrudan `/Admin` kontrol paneline yönlendirilir. Admin, ana sayfa ve
giriş/kayıt sayfaları dışındaki tüm sayfaları sitenin geri kalanından ayrışan ayrı bir düzende görür
(`Views/Shared/_AdminLayout.cshtml`, `wwwroot/css/admin.css`; seçim `Views/_ViewStart.cshtml` içinde role göre yapılır):
koyu yeşil yan menü (Genel / Klinik / Hesaplar), üstte "Yönetim Paneli" başlığı ve **Admin** rozeti, onay bekleyen
talep sayısını gösteren sayaç. Mobilde yan menü ☰ düğmesiyle açılır. Veteriner ve üye hesapları normal site düzenini
kullanmaya devam eder; admin ana sayfaya döndüğünde menüde "Yönetim Paneli" düğmesi görünür.

- **Kontrol paneli** (`AdminController.Index`): üstte hayvan fotoğraflı bir karşılama bandı (fotoğraflar sayfa açılırken
  sırayla belirir ve hafifçe süzülür; sayılar `wwwroot/js/admin.js` ile 0'dan sayarak gelir), onay bekleyen talep, bugünkü randevu, bu ayın cirosu ve üye sayısı;
  bugünkü program tablosu (başlamış randevuyu "tamamlandı" işaretleme), onay bekleyen taleplerin buradan onaylanıp
  reddedilmesi, önümüzdeki 7 günün doluluk grafiği, hızlı işlemler ve hekimlerin günlük randevu sayıları.
- **Kullanıcılar** (`/Admin/Kullanicilar`): sisteme giriş yapabilen tüm hesaplar, role göre filtrelenebilir.
- **Yönetici ekle** (`/Admin/YoneticiEkle`): yalnızca mevcut bir admin, "Admin" rolünde yeni bir hesap açabilir.
- **Veteriner hekim hesabı:** "Veteriner Hesabı Ekle" düğmesi veteriner formunu açar; e-posta ve "Giriş Hesabı Şifresi"
  doldurulursa hekim kaydıyla birlikte "Veteriner" rolünde giriş hesabı da oluşturulur, ardından çalışma saatleri tanımlanır.

> Fotoğraflar [Unsplash](https://unsplash.com) üzerinden, Unsplash Lisansı ile ücretsiz kullanılmaktadır (`wwwroot/img/`).

## Proje Yapısı

```
VetKlinik/
├── Controllers/        MVC controller'ları (+ Api/ altında REST API)
├── Data/               AppDbContext, DbSeeder, Migrations
├── Dtos/               API veri transfer nesneleri
├── Mcp/                MCP araçları
├── Models/             Entity sınıfları ve enum'lar
├── Services/           RandevuServisi (iş kuralları)
├── ViewModels/         Form modelleri
├── Views/              Razor görünümleri
└── wwwroot/            CSS (site.css, admin.css), JavaScript (jQuery), img/ (ana sayfa fotoğrafları)
```
