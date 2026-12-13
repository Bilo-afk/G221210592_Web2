using System.ComponentModel;
using System.Globalization;
using Microsoft.EntityFrameworkCore;
using ModelContextProtocol.Server;
using VetKlinik.Data;
using VetKlinik.Models;
using VetKlinik.Services;

namespace VetKlinik.Mcp;

/// <summary>
/// MCP (Model Context Protocol) araçları: yapay zekâ asistanları (Claude vb.) bu metotları
/// /mcp uç noktası üzerinden araç olarak çağırabilir. İş kuralları RandevuServisi'nden gelir.
/// </summary>
[McpServerToolType]
public static class KlinikAraclari
{
    [McpServerTool(Name = "hizmetleri_listele", ReadOnly = true)]
    [Description("Klinikte verilen aktif hizmetleri süre (dakika) ve ücret (TL) bilgisiyle listeler.")]
    public static async Task<object> HizmetleriListele(AppDbContext db) =>
        await db.Hizmetler.Where(h => h.Aktif).OrderBy(h => h.Ad)
            .Select(h => new { h.Id, h.Ad, h.Aciklama, h.SureDakika, UcretTL = h.Ucret })
            .ToListAsync();

    [McpServerTool(Name = "veterinerleri_listele", ReadOnly = true)]
    [Description("Aktif veteriner hekimleri, uzmanlık alanlarını, verdikleri hizmetleri ve haftalık çalışma saatlerini listeler.")]
    public static async Task<object> VeterinerleriListele(
        AppDbContext db,
        [Description("İsteğe bağlı: sadece bu hizmeti veren veterinerler (hizmet Id'si).")] int? hizmetId = null)
    {
        var sorgu = db.Veterinerler.Where(v => v.Aktif);
        if (hizmetId.HasValue) sorgu = sorgu.Where(v => v.Hizmetler.Any(h => h.Id == hizmetId));
        var liste = await sorgu
            .Include(v => v.Hizmetler).Include(v => v.CalismaSaatleri)
            .OrderBy(v => v.Ad).AsNoTracking().ToListAsync();

        return liste.Select(v => new
        {
            v.Id,
            v.AdSoyad,
            v.UzmanlikAlani,
            Hizmetler = v.Hizmetler.Where(h => h.Aktif).Select(h => new { h.Id, h.Ad }),
            CalismaSaatleri = v.CalismaSaatleri.OrderBy(c => ((int)c.Gun + 6) % 7)
                .Select(c => $"{c.Gun.GunAdi()} {c.BaslangicSaati:HH\\:mm}-{c.BitisSaati:HH\\:mm}")
        });
    }

    [McpServerTool(Name = "musait_saatleri_getir", ReadOnly = true)]
    [Description("Bir veterinerin belirli bir günde, seçilen hizmet için randevu alınabilecek boş başlangıç saatlerini döndürür.")]
    public static async Task<object> MusaitSaatleriGetir(
        AppDbContext db, RandevuServisi servis,
        [Description("Veteriner Id'si")] int veterinerId,
        [Description("Hizmet Id'si")] int hizmetId,
        [Description("Tarih, yyyy-MM-dd biçiminde (ör. 2026-12-10)")] string tarih)
    {
        if (!DateOnly.TryParseExact(tarih, "yyyy-MM-dd", CultureInfo.InvariantCulture, DateTimeStyles.None, out var gun))
            return new { hata = "Tarih yyyy-MM-dd biçiminde olmalıdır." };
        var saatler = await servis.MusaitSaatlerAsync(veterinerId, hizmetId, gun);
        return new
        {
            tarih = gun.ToString("yyyy-MM-dd"),
            gunAdi = gun.DayOfWeek.GunAdi(),
            musaitSaatler = saatler.Select(s => s.ToString("HH:mm")),
            not = saatler.Count == 0 ? "Bu gün için uygun saat yok (veteriner çalışmıyor, hizmeti vermiyor veya dolu)." : null
        };
    }

    [McpServerTool(Name = "hayvan_bilgisi", ReadOnly = true)]
    [Description("Adına göre evcil hayvan(lar)ı arar; sahibi, yaşı, aşı geçmişi, sıradaki aşı ve yaklaşan randevularını döndürür. Ör: 'Pamuk'un sıradaki aşısı ne zaman?' Üye anahtarıyla yalnızca kendi hayvanları aranır.")]
    public static async Task<object> HayvanBilgisi(
        AppDbContext db, IHttpContextAccessor erisim,
        [Description("Hayvanın adı (veya adının bir kısmı)")] string hayvanAdi)
    {
        var ben = await McpKullanici.GetirAsync(erisim, db);
        var ara = hayvanAdi.Trim().ToLower();
        var kaynak = db.Hayvanlar.AsQueryable();
        // Üye yalnızca kendi hayvanlarını görür; admin ve veterinerler tüm hastaları görebilir (MVC ile aynı kural).
        if (ben.Uye) kaynak = kaynak.Where(h => h.SahipId == ben.Id);
        var hayvanlar = await kaynak
            .Include(h => h.Sahip)
            .Include(h => h.AsiKayitlari)
            .Include(h => h.Randevular).ThenInclude(r => r.Veteriner)
            .Include(h => h.Randevular).ThenInclude(r => r.Hizmet)
            .Where(h => h.Ad.ToLower().Contains(ara))
            .AsNoTracking().ToListAsync();

        if (hayvanlar.Count == 0) return new { hata = $"'{hayvanAdi}' adında hayvan bulunamadı." };

        var bugun = DateOnly.FromDateTime(DateTime.Today);
        return hayvanlar.Select(h => new
        {
            h.Id,
            h.Ad,
            h.Tur,
            h.Irk,
            Cinsiyet = h.Cinsiyet.Goster(),
            h.Yas,
            h.Kilo,
            Sahip = h.Sahip?.AdSoyad,
            AsiGecmisi = h.AsiKayitlari.OrderByDescending(a => a.UygulamaTarihi)
                .Select(a => new { a.AsiAdi, Uygulama = a.UygulamaTarihi.ToString("yyyy-MM-dd"), SonrakiDoz = a.SonrakiDozTarihi?.ToString("yyyy-MM-dd") }),
            SiradakiAsi = h.AsiKayitlari
                .Where(a => a.SonrakiDozTarihi.HasValue
                            && !h.AsiKayitlari.Any(b => b.AsiAdi == a.AsiAdi && b.UygulamaTarihi > a.UygulamaTarihi))
                .OrderBy(a => a.SonrakiDozTarihi)
                .Select(a => new
                {
                    a.AsiAdi,
                    Tarih = a.SonrakiDozTarihi!.Value.ToString("yyyy-MM-dd"),
                    KalanGun = a.SonrakiDozTarihi.Value.DayNumber - bugun.DayNumber
                })
                .FirstOrDefault(),
            YaklasanRandevular = h.Randevular
                .Where(r => r.BaslangicZamani >= DateTime.Now && RandevuServisi.AktifDurumlar.Contains(r.Durum))
                .OrderBy(r => r.BaslangicZamani)
                .Select(r => new { r.Id, Zaman = r.BaslangicZamani.ToString("yyyy-MM-dd HH:mm"), Veteriner = r.Veteriner?.AdSoyad, Hizmet = r.Hizmet?.Ad, Durum = r.Durum.Goster() })
        });
    }

    [McpServerTool(Name = "randevulari_listele", ReadOnly = true)]
    [Description("Randevuları listeler. Durum (Bekliyor, Onaylandi, Reddedildi, IptalEdildi, Tamamlandi), veteriner ve tarih ile filtrelenebilir. Üye kendi hayvanlarının, veteriner kendi randevularını, admin tümünü görür.")]
    public static async Task<object> RandevulariListele(
        AppDbContext db, IHttpContextAccessor erisim,
        [Description("İsteğe bağlı durum filtresi: Bekliyor, Onaylandi, Reddedildi, IptalEdildi, Tamamlandi")] string? durum = null,
        [Description("İsteğe bağlı veteriner Id'si")] int? veterinerId = null,
        [Description("İsteğe bağlı tarih (yyyy-MM-dd); verilirse sadece o günün randevuları")] string? tarih = null)
    {
        var ben = await McpKullanici.GetirAsync(erisim, db);
        var sorgu = db.Randevular.AsNoTracking();
        // Admin: tümü · Veteriner: kendi randevuları · Üye: kendi hayvanlarının randevuları
        if (!ben.Admin)
            sorgu = ben.Veteriner
                ? sorgu.Where(r => r.VeterinerId == ben.VeterinerId)
                : sorgu.Where(r => r.Hayvan!.SahipId == ben.Id);
        if (!string.IsNullOrWhiteSpace(durum))
        {
            if (!Enum.TryParse<RandevuDurumu>(durum, true, out var d))
                return new { hata = "Geçersiz durum. Geçerli değerler: " + string.Join(", ", Enum.GetNames<RandevuDurumu>()) };
            sorgu = sorgu.Where(r => r.Durum == d);
        }
        if (veterinerId.HasValue) sorgu = sorgu.Where(r => r.VeterinerId == veterinerId);
        if (!string.IsNullOrWhiteSpace(tarih))
        {
            if (!DateOnly.TryParseExact(tarih, "yyyy-MM-dd", CultureInfo.InvariantCulture, DateTimeStyles.None, out var gun))
                return new { hata = "Tarih yyyy-MM-dd biçiminde olmalıdır." };
            var bas = gun.ToDateTime(TimeOnly.MinValue);
            var bit = bas.AddDays(1);
            sorgu = sorgu.Where(r => r.BaslangicZamani >= bas && r.BaslangicZamani < bit);
        }

        var liste = await sorgu
            .OrderBy(r => r.BaslangicZamani)
            .Take(100)
            .Select(r => new
            {
                r.Id,
                Hayvan = r.Hayvan!.Ad,
                Sahip = r.Hayvan.Sahip!.Ad + " " + r.Hayvan.Sahip.Soyad,
                Veteriner = r.Veteriner!.Ad + " " + r.Veteriner.Soyad,
                Hizmet = r.Hizmet!.Ad,
                r.BaslangicZamani,
                r.BitisZamani,
                r.Ucret,
                r.Durum
            })
            .ToListAsync();

        return liste.Select(r => new
        {
            r.Id, r.Hayvan, r.Sahip, r.Veteriner, r.Hizmet,
            Baslangic = r.BaslangicZamani.ToString("yyyy-MM-dd HH:mm"),
            Bitis = r.BitisZamani.ToString("HH:mm"),
            UcretTL = r.Ucret,
            Durum = r.Durum.Goster()
        });
    }

    [McpServerTool(Name = "randevu_olustur", Destructive = false)]
    [Description("Kayıtlı bir hayvan için 'Bekliyor' durumunda randevu talebi oluşturur. Çakışma, çalışma saati ve hizmet uygunluğu kontrol edilir. Önce musait_saatleri_getir ile boş saat bulunmalıdır.")]
    public static async Task<object> RandevuOlustur(
        RandevuServisi servis, AppDbContext db, IHttpContextAccessor erisim,
        [Description("Hayvan Id'si (hayvan_bilgisi aracından)")] int hayvanId,
        [Description("Veteriner Id'si")] int veterinerId,
        [Description("Hizmet Id'si")] int hizmetId,
        [Description("Başlangıç zamanı, yyyy-MM-dd HH:mm biçiminde (ör. 2026-12-10 14:30)")] string baslangic,
        [Description("İsteğe bağlı not / şikâyet")] string? notlar = null)
    {
        if (!DateTime.TryParseExact(baslangic, "yyyy-MM-dd HH:mm", CultureInfo.InvariantCulture, DateTimeStyles.None, out var zaman))
            return new { basarili = false, mesaj = "Başlangıç zamanı yyyy-MM-dd HH:mm biçiminde olmalıdır." };

        // Randevuyu üye kendi hayvanı için, admin ise herhangi bir hayvan için alabilir (MVC'deki Create ile aynı).
        var ben = await McpKullanici.GetirAsync(erisim, db);
        if (ben.Veteriner && !ben.Admin)
            return new { basarili = false, mesaj = "Veteriner hesabıyla randevu oluşturulamaz; randevuyu hayvan sahibi alır." };
        if (ben.Uye && !await db.Hayvanlar.AnyAsync(h => h.Id == hayvanId && h.SahipId == ben.Id))
            return new { basarili = false, mesaj = "Bu Id ile size ait bir hayvan bulunamadı." };

        var sonuc = await servis.OlusturAsync(hayvanId, veterinerId, hizmetId, zaman, notlar);
        return new { basarili = sonuc.Basarili, mesaj = sonuc.Mesaj, randevuId = sonuc.Randevu?.Id };
    }

    [McpServerTool(Name = "randevu_durumu_guncelle", Destructive = true)]
    [Description("Bir randevunun durumunu değiştirir: Onaylandi, Reddedildi, IptalEdildi veya Tamamlandi. Sadece geçerli geçişlere izin verilir (ör. Bekliyor → Onaylandi).")]
    public static async Task<object> RandevuDurumuGuncelle(
        RandevuServisi servis, AppDbContext db, IHttpContextAccessor erisim,
        [Description("Randevu Id'si")] int randevuId,
        [Description("Yeni durum: Onaylandi, Reddedildi, IptalEdildi veya Tamamlandi")] string yeniDurum)
    {
        if (!Enum.TryParse<RandevuDurumu>(yeniDurum, true, out var durum) || durum == RandevuDurumu.Bekliyor)
            return new { basarili = false, mesaj = "Geçersiz durum. Geçerli değerler: Onaylandi, Reddedildi, IptalEdildi, Tamamlandi" };

        // Yetki (RandevuYonetimiController ile aynı): admin her randevuyu, veteriner kendi randevusunu yönetir;
        // üye yalnızca kendi hayvanının randevusunu başlamadan önce iptal edebilir.
        var ben = await McpKullanici.GetirAsync(erisim, db);
        var randevu = await db.Randevular.Include(r => r.Hayvan).AsNoTracking().FirstOrDefaultAsync(r => r.Id == randevuId);
        if (randevu is null || (!ben.Admin && !(ben.Veteriner && randevu.VeterinerId == ben.VeterinerId)
                                && randevu.Hayvan?.SahipId != ben.Id))
            return new { basarili = false, mesaj = "Bu Id ile erişebileceğiniz bir randevu bulunamadı." };
        if (ben.Uye)
        {
            if (durum != RandevuDurumu.IptalEdildi)
                return new { basarili = false, mesaj = "Üyeler yalnızca kendi randevularını iptal edebilir (IptalEdildi)." };
            if (randevu.BaslangicZamani <= DateTime.Now)
                return new { basarili = false, mesaj = "Başlamış veya geçmiş bir randevu iptal edilemez." };
        }
        var sonuc = await servis.DurumDegistirAsync(randevuId, durum);
        return new { basarili = sonuc.Basarili, mesaj = sonuc.Mesaj };
    }

    [McpServerTool(Name = "klinik_ozeti", ReadOnly = true)]
    [Description("Klinik genel istatistiklerini döndürür: bugünkü ve bekleyen randevular, durum dağılımı, tamamlanan randevu cirosu, önümüzdeki 30 günde dozu gelen aşı sayısı. Yalnızca yönetici.")]
    public static async Task<object> KlinikOzeti(AppDbContext db, IHttpContextAccessor erisim)
    {
        // Kliniğin tamamına ait sayılar ve ciro yalnızca yöneticiye açıktır (Raporlar sayfası gibi).
        var ben = await McpKullanici.GetirAsync(erisim, db);
        if (!ben.Admin) return new { hata = "Klinik özeti yalnızca yönetici hesabıyla görüntülenebilir." };

        var bugun = DateTime.Today;
        var bugunTarih = DateOnly.FromDateTime(bugun);
        var durumlar = await db.Randevular.GroupBy(r => r.Durum).Select(g => new { g.Key, Sayi = g.Count() }).ToListAsync();
        return new
        {
            BugunkuRandevular = await db.Randevular.CountAsync(r => r.BaslangicZamani >= bugun && r.BaslangicZamani < bugun.AddDays(1)
                                                                  && RandevuServisi.AktifDurumlar.Contains(r.Durum)),
            OnayBekleyen = await db.Randevular.CountAsync(r => r.Durum == RandevuDurumu.Bekliyor && r.BaslangicZamani > DateTime.Now),
            DurumDagilimi = durumlar.ToDictionary(d => d.Key.Goster(), d => d.Sayi),
            TamamlananCiroTL = await db.Randevular.Where(r => r.Durum == RandevuDurumu.Tamamlandi).SumAsync(r => r.Ucret),
            HayvanSayisi = await db.Hayvanlar.CountAsync(),
            OtuzGunIcindeDozuGelenAsi = await db.AsiKayitlari.CountAsync(a => a.SonrakiDozTarihi != null
                && a.SonrakiDozTarihi <= bugunTarih.AddDays(30)
                && !db.AsiKayitlari.Any(b => b.HayvanId == a.HayvanId && b.AsiAdi == a.AsiAdi && b.UygulamaTarihi > a.UygulamaTarihi))
        };
    }
}
