using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using VetKlinik.Data;
using VetKlinik.Dtos;
using VetKlinik.Models;
using VetKlinik.Services;

namespace VetKlinik.Controllers.Api;

/// <summary>
/// Randevu REST API'si (oturum çerezi ile).
/// GET  /api/randevular/{id} → 200 / 403 / 404
/// POST /api/randevular      → 201 Created (Location başlığıyla) / 400 / 401 / 403 / 404
/// İş kuralları (mesai, çakışma, hizmet uyumu) MVC ve MCP ile aynı RandevuServisi'nden gelir.
/// Gövde yalnızca application/json kabul edilir (başka içerik türü 415 alır); bu, çerezli isteklerde
/// sitelerarası basit form gönderimlerini de engeller.
/// </summary>
[ApiController]
[Route("api/randevular")]
[Produces("application/json")]
[Authorize]
public class RandevularApiController : ControllerBase
{
    private readonly AppDbContext _db;
    private readonly RandevuServisi _servis;

    public RandevularApiController(AppDbContext db, RandevuServisi servis)
    {
        _db = db;
        _servis = servis;
    }

    private string KullaniciId => User.FindFirstValue(ClaimTypes.NameIdentifier)!;

    /// <summary>GET /api/randevular/5 — üye kendi hayvanının, veteriner kendi, admin her randevuyu görür.</summary>
    [HttpGet("{id:int}")]
    [ProducesResponseType(typeof(RandevuDto), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<RandevuDto>> Getir(int id)
    {
        var r = await _db.Randevular
            .Include(x => x.Hayvan).ThenInclude(h => h!.Sahip)
            .Include(x => x.Veteriner).Include(x => x.Hizmet)
            .AsNoTracking().FirstOrDefaultAsync(x => x.Id == id);
        if (r is null) return NotFound(new { hata = "Randevu bulunamadı." });

        var admin = User.IsInRole(Roller.Admin);
        var kendiVeterinerKaydi = User.IsInRole(Roller.Veteriner)
                                  && await _db.Veterinerler.AnyAsync(v => v.Id == r.VeterinerId && v.KullaniciId == KullaniciId);
        if (!admin && !kendiVeterinerKaydi && r.Hayvan?.SahipId != KullaniciId) return Forbid();

        return Dto(r);
    }

    /// <summary>
    /// POST /api/randevular — "Bekliyor" durumunda randevu talebi oluşturur.
    /// Üye yalnızca kendi hayvanı için, admin herhangi bir hayvan için oluşturabilir.
    /// </summary>
    [HttpPost]
    [Consumes("application/json")]
    [Authorize(Roles = Roller.Uye + "," + Roller.Admin)]
    [ProducesResponseType(typeof(RandevuDto), StatusCodes.Status201Created)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<RandevuDto>> Olustur(RandevuOlusturDto istek)
    {
        var hayvan = await _db.Hayvanlar.AsNoTracking().FirstOrDefaultAsync(h => h.Id == istek.HayvanId);
        if (hayvan is null) return NotFound(new { hata = "Hayvan bulunamadı." });
        if (!User.IsInRole(Roller.Admin) && hayvan.SahipId != KullaniciId)
            return StatusCode(StatusCodes.Status403Forbidden, new { hata = "Yalnızca kendi hayvanınız için randevu oluşturabilirsiniz." });

        var sonuc = await _servis.OlusturAsync(istek.HayvanId, istek.VeterinerId, istek.HizmetId, istek.Baslangic!.Value, istek.Notlar);
        if (!sonuc.Basarili) return BadRequest(new { hata = sonuc.Mesaj });

        var randevu = await _db.Randevular
            .Include(x => x.Hayvan).ThenInclude(h => h!.Sahip)
            .Include(x => x.Veteriner).Include(x => x.Hizmet)
            .AsNoTracking().FirstAsync(x => x.Id == sonuc.Randevu!.Id);
        return CreatedAtAction(nameof(Getir), new { id = randevu.Id }, Dto(randevu));
    }

    private static RandevuDto Dto(Randevu r) => new(
        r.Id, r.Hayvan!.Ad, r.Hayvan.Tur, r.Hayvan.Sahip!.Ad + " " + r.Hayvan.Sahip.Soyad,
        r.Veteriner!.Ad + " " + r.Veteriner.Soyad, r.Hizmet!.Ad,
        r.BaslangicZamani, r.BitisZamani, r.Ucret, r.Durum.Goster());
}
