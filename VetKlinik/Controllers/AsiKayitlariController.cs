using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;
using VetKlinik.Data;
using VetKlinik.Models;

namespace VetKlinik.Controllers;

/// <summary>
/// Aşı geçmişi. Hayvan sahibi (klinik dışında yapılan aşılar dahil), veteriner ve admin kayıt ekleyebilir.
/// </summary>
[Authorize]
public class AsiKayitlariController : KlinikController
{
    public AsiKayitlariController(AppDbContext db) : base(db) { }

    /// <summary>Önümüzdeki X gün içinde dozu gelen ve gecikmiş aşılar.</summary>
    public async Task<IActionResult> Index(int gun = 30)
    {
        gun = Math.Clamp(gun, 1, 365);
        var bugun = DateOnly.FromDateTime(DateTime.Today);
        var sinir = bugun.AddDays(gun);

        var sorgu = Db.AsiKayitlari
            .Include(a => a.Hayvan).ThenInclude(h => h!.Sahip)
            .Where(a => a.SonrakiDozTarihi != null && a.SonrakiDozTarihi <= sinir)
            // Aynı aşı için daha sonra yeni doz girilmişse eski kaydı gösterme
            .Where(a => !Db.AsiKayitlari.Any(b => b.HayvanId == a.HayvanId && b.AsiAdi == a.AsiAdi && b.UygulamaTarihi > a.UygulamaTarihi))
            .AsNoTracking();

        if (!AdminMi && !VeterinerMi)
            sorgu = sorgu.Where(a => a.Hayvan!.SahipId == KullaniciId);

        ViewBag.Gun = gun;
        ViewBag.Bugun = bugun;
        return View(await sorgu.OrderBy(a => a.SonrakiDozTarihi).ToListAsync());
    }

    public async Task<IActionResult> Create(int hayvanId)
    {
        var hayvan = await Db.Hayvanlar.FindAsync(hayvanId);
        if (hayvan is null) return NotFound();
        if (!HayvanaErisebilir(hayvan)) return Forbid();

        var vetId = VeterinerMi ? await BenimVeterinerIdAsync() : null;
        await FormVerileriAsync(hayvan, vetId);
        return View(new AsiKaydi { HayvanId = hayvanId, UygulamaTarihi = DateOnly.FromDateTime(DateTime.Today), VeterinerId = vetId });
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Create([Bind("HayvanId,AsiAdi,UygulamaTarihi,SonrakiDozTarihi,VeterinerId,Notlar")] AsiKaydi kayit)
    {
        var hayvan = await Db.Hayvanlar.FindAsync(kayit.HayvanId);
        if (hayvan is null) return NotFound();
        if (!HayvanaErisebilir(hayvan)) return Forbid();

        await AlanlariDogrulaAsync(kayit);
        if (!ModelState.IsValid)
        {
            await FormVerileriAsync(hayvan, kayit.VeterinerId);
            return View(kayit);
        }

        Db.AsiKayitlari.Add(kayit);
        await Db.SaveChangesAsync();
        Basari($"{hayvan.Ad} için '{kayit.AsiAdi}' aşı kaydı eklendi.");
        return RedirectToAction("Details", "Hayvanlar", new { id = kayit.HayvanId });
    }

    public async Task<IActionResult> Edit(int id)
    {
        var kayit = await Db.AsiKayitlari.Include(a => a.Hayvan).FirstOrDefaultAsync(a => a.Id == id);
        if (kayit is null) return NotFound();
        if (!HayvanaErisebilir(kayit.Hayvan!)) return Forbid();
        await FormVerileriAsync(kayit.Hayvan!, kayit.VeterinerId);
        return View(kayit);
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(int id, [Bind("Id,AsiAdi,UygulamaTarihi,SonrakiDozTarihi,VeterinerId,Notlar")] AsiKaydi model)
    {
        if (id != model.Id) return BadRequest();
        var kayit = await Db.AsiKayitlari.Include(a => a.Hayvan).FirstOrDefaultAsync(a => a.Id == id);
        if (kayit is null) return NotFound();
        if (!HayvanaErisebilir(kayit.Hayvan!)) return Forbid();

        model.HayvanId = kayit.HayvanId;
        await AlanlariDogrulaAsync(model);
        if (!ModelState.IsValid)
        {
            await FormVerileriAsync(kayit.Hayvan!, model.VeterinerId);
            model.Hayvan = kayit.Hayvan;
            return View(model);
        }

        kayit.AsiAdi = model.AsiAdi;
        kayit.UygulamaTarihi = model.UygulamaTarihi;
        kayit.SonrakiDozTarihi = model.SonrakiDozTarihi;
        kayit.VeterinerId = model.VeterinerId;
        kayit.Notlar = model.Notlar;
        await Db.SaveChangesAsync();
        Basari("Aşı kaydı güncellendi.");
        return RedirectToAction("Details", "Hayvanlar", new { id = kayit.HayvanId });
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Delete(int id)
    {
        var kayit = await Db.AsiKayitlari.Include(a => a.Hayvan).FirstOrDefaultAsync(a => a.Id == id);
        if (kayit is null) return NotFound();
        if (!HayvanaErisebilir(kayit.Hayvan!)) return Forbid();

        Db.AsiKayitlari.Remove(kayit);
        await Db.SaveChangesAsync();
        Basari($"'{kayit.AsiAdi}' aşı kaydı silindi.");
        return RedirectToAction("Details", "Hayvanlar", new { id = kayit.HayvanId });
    }

    private async Task AlanlariDogrulaAsync(AsiKaydi kayit)
    {
        if (kayit.UygulamaTarihi > DateOnly.FromDateTime(DateTime.Today))
            ModelState.AddModelError(nameof(AsiKaydi.UygulamaTarihi), "Uygulama tarihi gelecekte olamaz.");
        if (kayit.VeterinerId.HasValue && !await Db.Veterinerler.AnyAsync(v => v.Id == kayit.VeterinerId))
            ModelState.AddModelError(nameof(AsiKaydi.VeterinerId), "Geçerli bir veteriner seçiniz.");
    }

    private async Task FormVerileriAsync(Hayvan hayvan, int? seciliVet)
    {
        ViewBag.Hayvan = hayvan;
        ViewBag.Veterinerler = new SelectList(
            await Db.Veterinerler.OrderBy(v => v.Ad).Select(v => new { v.Id, AdSoyad = v.Ad + " " + v.Soyad }).ToListAsync(),
            "Id", "AdSoyad", seciliVet);
    }
}
