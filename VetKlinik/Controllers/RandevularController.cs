using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;
using VetKlinik.Data;
using VetKlinik.Models;
using VetKlinik.Services;
using VetKlinik.ViewModels;

namespace VetKlinik.Controllers;

/// <summary>Randevu listeleme, detay ve randevu alma (çakışma kontrolü RandevuServisi'nde).</summary>
[Authorize]
public class RandevularController : KlinikController
{
    private readonly RandevuServisi _servis;

    public RandevularController(AppDbContext db, RandevuServisi servis) : base(db) => _servis = servis;

    /// <summary>
    /// Üye: kendi hayvanlarının randevuları. Veteriner: kendi randevuları. Admin: tüm randevular.
    /// zaman = yaklasan | gecmis | tumu
    /// </summary>
    public async Task<IActionResult> Index(RandevuDurumu? durum, int? veterinerId, string zaman = "yaklasan")
    {
        var sorgu = Db.Randevular
            .Include(r => r.Hayvan).ThenInclude(h => h!.Sahip)
            .Include(r => r.Veteriner)
            .Include(r => r.Hizmet)
            .AsNoTracking();

        if (AdminMi)
        {
            if (veterinerId.HasValue) sorgu = sorgu.Where(r => r.VeterinerId == veterinerId);
            ViewBag.Veterinerler = new SelectList(
                await Db.Veterinerler.OrderBy(v => v.Ad).Select(v => new { v.Id, AdSoyad = v.Ad + " " + v.Soyad }).ToListAsync(),
                "Id", "AdSoyad", veterinerId);
        }
        else if (VeterinerMi)
        {
            var benimId = await BenimVeterinerIdAsync();
            sorgu = sorgu.Where(r => r.VeterinerId == benimId);
        }
        else
        {
            sorgu = sorgu.Where(r => r.Hayvan!.SahipId == KullaniciId);
        }

        if (durum.HasValue) sorgu = sorgu.Where(r => r.Durum == durum);

        var simdi = DateTime.Now;
        sorgu = zaman switch
        {
            "gecmis" => sorgu.Where(r => r.BaslangicZamani < simdi).OrderByDescending(r => r.BaslangicZamani),
            "tumu" => sorgu.OrderByDescending(r => r.BaslangicZamani),
            _ => sorgu.Where(r => r.BaslangicZamani >= simdi).OrderBy(r => r.BaslangicZamani)
        };

        ViewBag.Durum = durum;
        ViewBag.VeterinerId = veterinerId;
        ViewBag.Zaman = zaman;
        return View(await sorgu.ToListAsync());
    }

    public async Task<IActionResult> Details(int id)
    {
        var randevu = await Db.Randevular
            .Include(r => r.Hayvan).ThenInclude(h => h!.Sahip)
            .Include(r => r.Veteriner)
            .Include(r => r.Hizmet)
            .AsNoTracking()
            .FirstOrDefaultAsync(r => r.Id == id);
        if (randevu is null) return NotFound();

        var benimVetId = VeterinerMi ? await BenimVeterinerIdAsync() : null;
        var sahibi = randevu.Hayvan?.SahipId == KullaniciId;
        var kendiHastasi = benimVetId.HasValue && randevu.VeterinerId == benimVetId;
        if (!AdminMi && !sahibi && !kendiHastasi) return Forbid();

        ViewBag.Yonetebilir = AdminMi || kendiHastasi;
        ViewBag.IptalEdebilir = sahibi && randevu.BaslangicZamani > DateTime.Now && RandevuServisi.AktifDurumlar.Contains(randevu.Durum);
        return View(randevu);
    }

    /// <summary>
    /// Tamamlanan randevu için muayene notu girer/günceller.
    /// Yalnızca randevunun veterineri veya admin yapabilir; not 2000 karakterle sınırlıdır (sunucu doğrulaması).
    /// </summary>
    [HttpPost, ValidateAntiForgeryToken, Authorize(Roles = Roller.AdminVeyaVeteriner)]
    public async Task<IActionResult> MuayeneNotu(int id, string? muayeneNotu)
    {
        var randevu = await Db.Randevular.FirstOrDefaultAsync(r => r.Id == id);
        if (randevu is null) return NotFound();

        var benimVetId = VeterinerMi ? await BenimVeterinerIdAsync() : null;
        if (!AdminMi && randevu.VeterinerId != benimVetId) return Forbid();

        if (randevu.Durum != RandevuDurumu.Tamamlandi)
        {
            Hata("Muayene notu yalnızca tamamlanan randevulara girilebilir.");
            return RedirectToAction(nameof(Details), new { id });
        }

        var not = muayeneNotu?.Trim();
        if (not is { Length: > 2000 })
        {
            Hata("Muayene notu en fazla 2000 karakter olabilir.");
            return RedirectToAction(nameof(Details), new { id });
        }

        randevu.MuayeneNotu = string.IsNullOrEmpty(not) ? null : not;
        randevu.MuayeneNotuTarihi = randevu.MuayeneNotu is null ? null : DateTime.Now;
        await Db.SaveChangesAsync();
        Basari(randevu.MuayeneNotu is null ? "Muayene notu silindi." : "Muayene notu kaydedildi.");
        return RedirectToAction(nameof(Details), new { id });
    }

    [Authorize(Roles = Roller.Uye + "," + Roller.Admin)]
    public async Task<IActionResult> Create(int? hayvanId, int? hizmetId, int? veterinerId)
    {
        if (!await FormVerileriAsync())
        {
            Hata("Randevu alabilmek için önce bir evcil hayvan eklemelisiniz.");
            return RedirectToAction("Create", "Hayvanlar");
        }
        return View(new RandevuOlusturViewModel
        {
            HayvanId = hayvanId ?? 0,
            HizmetId = hizmetId ?? 0,
            VeterinerId = veterinerId ?? 0,
            Tarih = DateOnly.FromDateTime(DateTime.Today.AddDays(1))
        });
    }

    [HttpPost, ValidateAntiForgeryToken, Authorize(Roles = Roller.Uye + "," + Roller.Admin)]
    public async Task<IActionResult> Create(RandevuOlusturViewModel model)
    {
        var hayvan = await Db.Hayvanlar.FindAsync(model.HayvanId);
        if (hayvan is not null && !HayvaniDuzenleyebilir(hayvan))
            ModelState.AddModelError(nameof(model.HayvanId), "Sadece kendi hayvanınız için randevu alabilirsiniz.");

        if (ModelState.IsValid)
        {
            // Tüm iş kuralları (mesai, çakışma, hizmet-veteriner uyumu) serviste kontrol edilir.
            var baslangic = model.Tarih!.Value.ToDateTime(model.Saat!.Value);
            var sonuc = await _servis.OlusturAsync(model.HayvanId, model.VeterinerId, model.HizmetId, baslangic, model.Notlar);
            if (sonuc.Basarili)
            {
                Basari(sonuc.Mesaj);
                return RedirectToAction(nameof(Details), new { id = sonuc.Randevu!.Id });
            }
            ModelState.AddModelError(string.Empty, sonuc.Mesaj);
        }

        await FormVerileriAsync();
        return View(model);
    }

    /// <summary>Sihirbazdaki hayvan ve hizmet kartları. Hiç hayvan yoksa false döner.</summary>
    private async Task<bool> FormVerileriAsync()
    {
        var hayvanSorgu = Db.Hayvanlar.Include(h => h.Sahip).AsNoTracking();
        if (!AdminMi) hayvanSorgu = hayvanSorgu.Where(h => h.SahipId == KullaniciId);
        var hayvanlar = await hayvanSorgu.OrderBy(h => h.Ad).ToListAsync();

        ViewBag.Hayvanlar = hayvanlar;
        ViewBag.Hizmetler = await Db.Hizmetler
            .Where(h => h.Aktif && h.Veterinerler.Any(v => v.Aktif))
            .OrderBy(h => h.Ad).AsNoTracking().ToListAsync();
        return hayvanlar.Count > 0;
    }
}
