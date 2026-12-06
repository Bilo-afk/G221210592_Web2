using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using VetKlinik.Data;
using VetKlinik.Dtos;
using VetKlinik.Models;

namespace VetKlinik.Controllers.Api;

/// <summary>
/// Raporlama uçları (LINQ + DTO). Sadece Admin erişebilir.
/// Ciro = tamamlanan randevuların randevu anındaki ücretlerinin toplamı.
/// </summary>
[ApiController]
[Route("api/raporlar")]
[Produces("application/json")]
[Authorize(Roles = Roller.Admin)]
public class RaporlarApiController : ControllerBase
{
    private readonly AppDbContext _db;

    public RaporlarApiController(AppDbContext db) => _db = db;

    /// <summary>GET /api/raporlar/ozet — genel sayılar ve durum dağılımı.</summary>
    [HttpGet("ozet")]
    public async Task<GenelOzetDto> Ozet()
    {
        var bugun = DateTime.Today;
        var yarin = bugun.AddDays(1);
        var uyeRolId = await _db.Roles.Where(r => r.Name == Roller.Uye).Select(r => r.Id).FirstOrDefaultAsync();

        var durumlar = await _db.Randevular
            .GroupBy(r => r.Durum)
            .Select(g => new { Durum = g.Key, Sayi = g.Count() })
            .ToListAsync();

        return new GenelOzetDto(
            HizmetSayisi: await _db.Hizmetler.CountAsync(h => h.Aktif),
            VeterinerSayisi: await _db.Veterinerler.CountAsync(v => v.Aktif),
            UyeSayisi: await _db.UserRoles.CountAsync(ur => ur.RoleId == uyeRolId),
            HayvanSayisi: await _db.Hayvanlar.CountAsync(),
            ToplamRandevu: durumlar.Sum(d => d.Sayi),
            BekleyenRandevu: durumlar.Where(d => d.Durum == RandevuDurumu.Bekliyor).Sum(d => d.Sayi),
            BugunkuRandevu: await _db.Randevular.CountAsync(r => r.BaslangicZamani >= bugun && r.BaslangicZamani < yarin
                                                               && r.Durum != RandevuDurumu.Reddedildi && r.Durum != RandevuDurumu.IptalEdildi),
            TamamlananCiro: await _db.Randevular.Where(r => r.Durum == RandevuDurumu.Tamamlandi).SumAsync(r => r.Ucret),
            DurumDagilimi: Enum.GetValues<RandevuDurumu>()
                .Select(d => new DurumSayisiDto(d.Goster(), durumlar.FirstOrDefault(x => x.Durum == d)?.Sayi ?? 0)));
    }

    /// <summary>GET /api/raporlar/veteriner-performans?baslangic=2026-01-01&amp;bitis=2026-12-31</summary>
    [HttpGet("veteriner-performans")]
    public async Task<IEnumerable<VeterinerPerformansDto>> VeterinerPerformans(DateOnly? baslangic, DateOnly? bitis)
    {
        var randevular = TarihFiltresi(_db.Randevular, baslangic, bitis);

        var liste = await _db.Veterinerler
            .Select(v => new VeterinerPerformansDto(
                v.Id,
                v.Ad + " " + v.Soyad,
                v.UzmanlikAlani,
                randevular.Count(r => r.VeterinerId == v.Id),
                randevular.Count(r => r.VeterinerId == v.Id && r.Durum == RandevuDurumu.Tamamlandi),
                randevular.Count(r => r.VeterinerId == v.Id && r.Durum == RandevuDurumu.Bekliyor),
                randevular.Count(r => r.VeterinerId == v.Id && r.Durum == RandevuDurumu.Reddedildi),
                randevular.Where(r => r.VeterinerId == v.Id && r.Durum == RandevuDurumu.Tamamlandi).Sum(r => r.Ucret)))
            .ToListAsync();

        return liste.OrderByDescending(x => x.ToplamRandevu);
    }

    /// <summary>GET /api/raporlar/hizmet-istatistik — hangi hizmet ne kadar talep görüyor.</summary>
    [HttpGet("hizmet-istatistik")]
    public async Task<IEnumerable<HizmetIstatistikDto>> HizmetIstatistik(DateOnly? baslangic, DateOnly? bitis)
    {
        var randevular = TarihFiltresi(_db.Randevular, baslangic, bitis);
        var gunSayisi = baslangic.HasValue && bitis.HasValue ? Math.Max(1, bitis.Value.DayNumber - baslangic.Value.DayNumber + 1) : 30;

        var liste = await _db.Hizmetler
            .Select(h => new
            {
                h.Id,
                h.Ad,
                Sayi = randevular.Count(r => r.HizmetId == h.Id),
                Tamamlanan = randevular.Count(r => r.HizmetId == h.Id && r.Durum == RandevuDurumu.Tamamlandi),
                Ciro = randevular.Where(r => r.HizmetId == h.Id && r.Durum == RandevuDurumu.Tamamlandi).Sum(r => r.Ucret)
            })
            .OrderByDescending(x => x.Sayi)
            .ToListAsync();

        return liste.Select(x => new HizmetIstatistikDto(x.Id, x.Ad, x.Sayi, x.Tamamlanan, x.Ciro, Math.Round((double)x.Sayi / gunSayisi, 2)));
    }

    /// <summary>GET /api/raporlar/aylik?yil=2026 — aylara göre randevu sayısı ve ciro.</summary>
    [HttpGet("aylik")]
    public async Task<IEnumerable<AylikRandevuDto>> Aylik(int? yil)
    {
        var y = yil ?? DateTime.Today.Year;
        var veriler = await _db.Randevular
            .Where(r => r.BaslangicZamani.Year == y)
            .GroupBy(r => r.BaslangicZamani.Month)
            .Select(g => new
            {
                Ay = g.Key,
                Sayi = g.Count(),
                Ciro = g.Where(r => r.Durum == RandevuDurumu.Tamamlandi).Sum(r => r.Ucret)
            })
            .ToListAsync();

        var tr = System.Globalization.CultureInfo.GetCultureInfo("tr-TR");
        return Enumerable.Range(1, 12).Select(ay =>
        {
            var v = veriler.FirstOrDefault(x => x.Ay == ay);
            return new AylikRandevuDto(y, ay, tr.DateTimeFormat.GetMonthName(ay), v?.Sayi ?? 0, v?.Ciro ?? 0);
        });
    }

    /// <summary>GET /api/raporlar/tur-dagilimi — kayıtlı hayvanların türlere göre dağılımı.</summary>
    [HttpGet("tur-dagilimi")]
    public async Task<IEnumerable<TurDagilimiDto>> TurDagilimi() =>
        await _db.Hayvanlar
            .GroupBy(h => h.Tur)
            .OrderByDescending(g => g.Count())
            .Select(g => new TurDagilimiDto(g.Key, g.Count()))
            .ToListAsync();

    /// <summary>GET /api/raporlar/yaklasan-asilar?gun=30 — dozu yaklaşan veya geciken aşılar.</summary>
    [HttpGet("yaklasan-asilar")]
    public async Task<IEnumerable<YaklasanAsiDto>> YaklasanAsilar(int gun = 30)
    {
        var bugun = DateOnly.FromDateTime(DateTime.Today);
        var sinir = bugun.AddDays(Math.Clamp(gun, 1, 365));

        var liste = await _db.AsiKayitlari
            .Where(a => a.SonrakiDozTarihi != null && a.SonrakiDozTarihi <= sinir)
            .Where(a => !_db.AsiKayitlari.Any(b => b.HayvanId == a.HayvanId && b.AsiAdi == a.AsiAdi && b.UygulamaTarihi > a.UygulamaTarihi))
            .OrderBy(a => a.SonrakiDozTarihi)
            .Select(a => new
            {
                a.Id,
                Hayvan = a.Hayvan!.Ad,
                Sahip = a.Hayvan.Sahip!.Ad + " " + a.Hayvan.Sahip.Soyad,
                a.AsiAdi,
                a.UygulamaTarihi,
                Sonraki = a.SonrakiDozTarihi!.Value
            })
            .ToListAsync();

        return liste.Select(a => new YaklasanAsiDto(a.Id, a.Hayvan, a.Sahip, a.AsiAdi, a.UygulamaTarihi, a.Sonraki, a.Sonraki.DayNumber - bugun.DayNumber));
    }

    /// <summary>GET /api/raporlar/randevular?durum=Bekliyor&amp;veterinerId=1&amp;baslangic=..&amp;bitis=.. — filtreli randevu listesi.</summary>
    [HttpGet("randevular")]
    public async Task<IEnumerable<RandevuDto>> Randevular(RandevuDurumu? durum, int? veterinerId, DateOnly? baslangic, DateOnly? bitis)
    {
        var sorgu = TarihFiltresi(_db.Randevular, baslangic, bitis);
        if (durum.HasValue) sorgu = sorgu.Where(r => r.Durum == durum);
        if (veterinerId.HasValue) sorgu = sorgu.Where(r => r.VeterinerId == veterinerId);

        var liste = await sorgu
            .OrderBy(r => r.BaslangicZamani)
            .Select(r => new
            {
                r.Id,
                Hayvan = r.Hayvan!.Ad,
                r.Hayvan.Tur,
                Sahip = r.Hayvan.Sahip!.Ad + " " + r.Hayvan.Sahip.Soyad,
                Veteriner = r.Veteriner!.Ad + " " + r.Veteriner.Soyad,
                Hizmet = r.Hizmet!.Ad,
                r.BaslangicZamani,
                r.BitisZamani,
                r.Ucret,
                r.Durum
            })
            .ToListAsync();

        return liste.Select(r => new RandevuDto(r.Id, r.Hayvan, r.Tur, r.Sahip, r.Veteriner, r.Hizmet, r.BaslangicZamani, r.BitisZamani, r.Ucret, r.Durum.Goster()));
    }

    private static IQueryable<Randevu> TarihFiltresi(IQueryable<Randevu> sorgu, DateOnly? baslangic, DateOnly? bitis)
    {
        if (baslangic.HasValue)
        {
            var bas = baslangic.Value.ToDateTime(TimeOnly.MinValue);
            sorgu = sorgu.Where(r => r.BaslangicZamani >= bas);
        }
        if (bitis.HasValue)
        {
            var bit = bitis.Value.AddDays(1).ToDateTime(TimeOnly.MinValue);
            sorgu = sorgu.Where(r => r.BaslangicZamani < bit);
        }
        return sorgu;
    }
}
