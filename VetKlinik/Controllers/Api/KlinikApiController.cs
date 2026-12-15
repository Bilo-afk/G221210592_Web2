using System.Globalization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using VetKlinik.Data;
using VetKlinik.Dtos;
using VetKlinik.Models;
using VetKlinik.Services;

namespace VetKlinik.Controllers.Api;

/// <summary>Herkese açık klinik bilgileri (randevu formu da bu uçları kullanır).</summary>
[ApiController]
[Route("api")]
[Produces("application/json")]
public class KlinikApiController : ControllerBase
{
    private readonly AppDbContext _db;
    private readonly RandevuServisi _servis;

    public KlinikApiController(AppDbContext db, RandevuServisi servis)
    {
        _db = db;
        _servis = servis;
    }

    /// <summary>GET /api/hizmetler — aktif hizmetler.</summary>
    [HttpGet("hizmetler")]
    public async Task<IEnumerable<HizmetDto>> Hizmetler() =>
        await _db.Hizmetler
            .Where(h => h.Aktif)
            .OrderBy(h => h.Ad)
            .Select(h => new HizmetDto(h.Id, h.Ad, h.Aciklama, h.SureDakika, h.Ucret))
            .ToListAsync();

    /// <summary>GET /api/veterinerler?hizmetId=2 — aktif veterinerler (isteğe bağlı: hizmete göre filtre).</summary>
    [HttpGet("veterinerler")]
    public async Task<IEnumerable<VeterinerDto>> Veterinerler(int? hizmetId)
    {
        var sorgu = _db.Veterinerler.Where(v => v.Aktif);
        if (hizmetId.HasValue)
            sorgu = sorgu.Where(v => v.Hizmetler.Any(h => h.Id == hizmetId && h.Aktif));

        var liste = await sorgu
            .OrderBy(v => v.Ad).ThenBy(v => v.Soyad)
            .Select(v => new
            {
                v.Id,
                AdSoyad = v.Ad + " " + v.Soyad,
                v.UzmanlikAlani,
                Hizmetler = v.Hizmetler.Where(h => h.Aktif).OrderBy(h => h.Ad).Select(h => h.Ad).ToList(),
                Saatler = v.CalismaSaatleri.OrderBy(c => c.Gun).ThenBy(c => c.BaslangicSaati)
                    .Select(c => new { c.Gun, c.BaslangicSaati, c.BitisSaati }).ToList()
            })
            .ToListAsync();

        // Pazartesi ilk gün olacak şekilde sırala (DayOfWeek.Sunday = 0)
        return liste.Select(v => new VeterinerDto(
            v.Id, v.AdSoyad, v.UzmanlikAlani, v.Hizmetler,
            v.Saatler.OrderBy(s => ((int)s.Gun + 6) % 7).ThenBy(s => s.BaslangicSaati)
                .Select(s => new CalismaSaatiDto(s.Gun.GunAdi(), s.BaslangicSaati.ToString("HH:mm"), s.BitisSaati.ToString("HH:mm")))));
    }

    /// <summary>
    /// GET /api/veterinerler/1/musait-saatler?hizmetId=2&amp;tarih=2026-12-10
    /// İsteğe bağlı haricRandevuId: randevu düzenlenirken o randevunun kendi saati boş sayılır.
    /// </summary>
    [HttpGet("veterinerler/{id:int}/musait-saatler")]
    public async Task<ActionResult<MusaitSaatlerDto>> MusaitSaatler(int id, [FromQuery] int hizmetId, [FromQuery] string tarih, [FromQuery] int? haricRandevuId = null)
    {
        if (!DateOnly.TryParseExact(tarih, "yyyy-MM-dd", CultureInfo.InvariantCulture, DateTimeStyles.None, out var gun))
            return BadRequest(new { hata = "tarih yyyy-MM-dd biçiminde olmalıdır." });

        var hizmet = await _db.Hizmetler.FindAsync(hizmetId);
        if (hizmet is null) return NotFound(new { hata = "Hizmet bulunamadı." });
        if (!await _db.Veterinerler.AnyAsync(v => v.Id == id)) return NotFound(new { hata = "Veteriner bulunamadı." });

        var saatler = await _servis.MusaitSaatlerAsync(id, hizmetId, gun, haricRandevuId);
        return new MusaitSaatlerDto(id, hizmetId, gun.ToString("yyyy-MM-dd"), hizmet.SureDakika, saatler.Select(s => s.ToString("HH:mm")));
    }
}
