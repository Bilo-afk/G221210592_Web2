using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using VetKlinik.Data;
using VetKlinik.Models;

namespace VetKlinik.Controllers;

public class HizmetlerController : KlinikController
{
    public HizmetlerController(AppDbContext db) : base(db) { }

    // Herkes hizmet listesini görebilir; pasif hizmetleri sadece admin görür.
    public async Task<IActionResult> Index()
    {
        var sorgu = Db.Hizmetler.Include(h => h.Veterinerler.Where(v => v.Aktif)).AsNoTracking();
        if (!AdminMi) sorgu = sorgu.Where(h => h.Aktif);
        return View(await sorgu.OrderBy(h => h.Ad).ToListAsync());
    }

    [Authorize(Roles = Roller.Admin)]
    public IActionResult Create() => View(new Hizmet { SureDakika = 30 });

    [HttpPost, ValidateAntiForgeryToken, Authorize(Roles = Roller.Admin)]
    public async Task<IActionResult> Create([Bind("Ad,Aciklama,SureDakika,Ucret,Aktif")] Hizmet hizmet)
    {
        await AdBenzersizMiAsync(hizmet);
        if (!ModelState.IsValid) return View(hizmet);

        Db.Hizmetler.Add(hizmet);
        await Db.SaveChangesAsync();
        Basari($"'{hizmet.Ad}' hizmeti eklendi.");
        return RedirectToAction(nameof(Index));
    }

    [Authorize(Roles = Roller.Admin)]
    public async Task<IActionResult> Edit(int id)
    {
        var hizmet = await Db.Hizmetler.FindAsync(id);
        return hizmet is null ? NotFound() : View(hizmet);
    }

    [HttpPost, ValidateAntiForgeryToken, Authorize(Roles = Roller.Admin)]
    public async Task<IActionResult> Edit(int id, [Bind("Id,Ad,Aciklama,SureDakika,Ucret,Aktif")] Hizmet hizmet)
    {
        if (id != hizmet.Id) return BadRequest();
        await AdBenzersizMiAsync(hizmet);
        if (!ModelState.IsValid) return View(hizmet);

        var mevcut = await Db.Hizmetler.FindAsync(id);
        if (mevcut is null) return NotFound();
        mevcut.Ad = hizmet.Ad;
        mevcut.Aciklama = hizmet.Aciklama;
        mevcut.SureDakika = hizmet.SureDakika;
        mevcut.Ucret = hizmet.Ucret;
        mevcut.Aktif = hizmet.Aktif;
        await Db.SaveChangesAsync();
        Basari($"'{hizmet.Ad}' hizmeti güncellendi. (Mevcut randevuların süre ve ücreti değişmez.)");
        return RedirectToAction(nameof(Index));
    }

    [Authorize(Roles = Roller.Admin)]
    public async Task<IActionResult> Delete(int id)
    {
        var hizmet = await Db.Hizmetler.AsNoTracking().FirstOrDefaultAsync(h => h.Id == id);
        if (hizmet is null) return NotFound();
        ViewBag.RandevuSayisi = await Db.Randevular.CountAsync(r => r.HizmetId == id);
        return View(hizmet);
    }

    [HttpPost, ActionName("Delete"), ValidateAntiForgeryToken, Authorize(Roles = Roller.Admin)]
    public async Task<IActionResult> DeleteConfirmed(int id)
    {
        var hizmet = await Db.Hizmetler.Include(h => h.Veterinerler).FirstOrDefaultAsync(h => h.Id == id);
        if (hizmet is null) return NotFound();

        if (await Db.Randevular.AnyAsync(r => r.HizmetId == id))
        {
            // Geçmiş randevular korunmalı: silmek yerine pasife al.
            hizmet.Aktif = false;
            await Db.SaveChangesAsync();
            Hata($"'{hizmet.Ad}' hizmetine ait randevular olduğu için silinemedi; pasif duruma alındı.");
            return RedirectToAction(nameof(Index));
        }

        Db.Hizmetler.Remove(hizmet);
        await Db.SaveChangesAsync();
        Basari($"'{hizmet.Ad}' hizmeti silindi.");
        return RedirectToAction(nameof(Index));
    }

    private async Task AdBenzersizMiAsync(Hizmet hizmet)
    {
        var ad = hizmet.Ad?.Trim() ?? string.Empty;
        hizmet.Ad = ad;
        if (await Db.Hizmetler.AnyAsync(h => h.Ad.ToLower() == ad.ToLower() && h.Id != hizmet.Id))
            ModelState.AddModelError(nameof(Hizmet.Ad), "Bu isimde bir hizmet zaten var.");
    }
}
