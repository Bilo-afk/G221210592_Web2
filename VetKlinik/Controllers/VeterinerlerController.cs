using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using VetKlinik.Data;
using VetKlinik.Models;
using VetKlinik.ViewModels;

namespace VetKlinik.Controllers;

public class VeterinerlerController : KlinikController
{
    private readonly UserManager<Kullanici> _userManager;

    public VeterinerlerController(AppDbContext db, UserManager<Kullanici> userManager) : base(db)
        => _userManager = userManager;

    public async Task<IActionResult> Index()
    {
        var sorgu = Db.Veterinerler
            .Include(v => v.Hizmetler.Where(h => h.Aktif))
            .Include(v => v.CalismaSaatleri)
            .AsNoTracking();
        if (!AdminMi) sorgu = sorgu.Where(v => v.Aktif);
        return View(await sorgu.OrderBy(v => v.Ad).ThenBy(v => v.Soyad).ToListAsync());
    }

    public async Task<IActionResult> Details(int id)
    {
        var vet = await Db.Veterinerler
            .Include(v => v.Hizmetler)
            .Include(v => v.CalismaSaatleri)
            .Include(v => v.Kullanici)
            .AsNoTracking()
            .FirstOrDefaultAsync(v => v.Id == id);
        if (vet is null || (!vet.Aktif && !AdminMi)) return NotFound();

        if (AdminMi || VeterinerMi)
        {
            var bugun = DateTime.Today;
            ViewBag.YaklasanRandevular = await Db.Randevular
                .Include(r => r.Hayvan).Include(r => r.Hizmet)
                .Where(r => r.VeterinerId == id && r.BaslangicZamani >= bugun
                            && (r.Durum == RandevuDurumu.Bekliyor || r.Durum == RandevuDurumu.Onaylandi))
                .OrderBy(r => r.BaslangicZamani)
                .Take(10)
                .AsNoTracking()
                .ToListAsync();
        }
        return View(vet);
    }

    [Authorize(Roles = Roller.Admin)]
    public async Task<IActionResult> Create() =>
        View(new VeterinerFormViewModel { TumHizmetler = await AktifHizmetlerAsync() });

    [HttpPost, ValidateAntiForgeryToken, Authorize(Roles = Roller.Admin)]
    public async Task<IActionResult> Create(VeterinerFormViewModel model)
    {
        HesapAlanlariniDogrula(model);
        if (!ModelState.IsValid)
        {
            model.TumHizmetler = await AktifHizmetlerAsync();
            return View(model);
        }

        var vet = model.Veteriner;
        vet.Id = 0;
        vet.Hizmetler = await Db.Hizmetler.Where(h => model.SeciliHizmetIdler.Contains(h.Id)).ToListAsync();

        if (!string.IsNullOrWhiteSpace(model.HesapSifresi))
        {
            var hesap = await HesapOlusturAsync(vet, model.HesapSifresi);
            if (hesap is null)
            {
                model.TumHizmetler = await AktifHizmetlerAsync();
                return View(model);
            }
            vet.KullaniciId = hesap.Id;
        }

        Db.Veterinerler.Add(vet);
        await Db.SaveChangesAsync();
        Basari($"{vet.AdSoyad} eklendi. Şimdi çalışma saatlerini tanımlayın.");
        return RedirectToAction(nameof(Details), new { id = vet.Id });
    }

    [Authorize(Roles = Roller.Admin)]
    public async Task<IActionResult> Edit(int id)
    {
        var vet = await Db.Veterinerler.Include(v => v.Hizmetler).AsNoTracking().FirstOrDefaultAsync(v => v.Id == id);
        if (vet is null) return NotFound();
        return View(new VeterinerFormViewModel
        {
            Veteriner = vet,
            SeciliHizmetIdler = vet.Hizmetler.Select(h => h.Id).ToList(),
            HesabiVar = vet.KullaniciId != null,
            TumHizmetler = await AktifHizmetlerAsync(vet.Hizmetler.Select(h => h.Id))
        });
    }

    [HttpPost, ValidateAntiForgeryToken, Authorize(Roles = Roller.Admin)]
    public async Task<IActionResult> Edit(int id, VeterinerFormViewModel model)
    {
        if (id != model.Veteriner.Id) return BadRequest();
        var vet = await Db.Veterinerler.Include(v => v.Hizmetler).FirstOrDefaultAsync(v => v.Id == id);
        if (vet is null) return NotFound();

        model.HesabiVar = vet.KullaniciId != null;
        if (!model.HesabiVar) HesapAlanlariniDogrula(model);
        if (!ModelState.IsValid)
        {
            model.TumHizmetler = await AktifHizmetlerAsync(model.SeciliHizmetIdler);
            return View(model);
        }

        vet.Ad = model.Veteriner.Ad;
        vet.Soyad = model.Veteriner.Soyad;
        vet.UzmanlikAlani = model.Veteriner.UzmanlikAlani;
        vet.Telefon = model.Veteriner.Telefon;
        vet.Email = model.Veteriner.Email;
        vet.Aktif = model.Veteriner.Aktif;

        vet.Hizmetler.Clear();
        foreach (var h in await Db.Hizmetler.Where(h => model.SeciliHizmetIdler.Contains(h.Id)).ToListAsync())
            vet.Hizmetler.Add(h);

        if (!model.HesabiVar && !string.IsNullOrWhiteSpace(model.HesapSifresi))
        {
            var hesap = await HesapOlusturAsync(vet, model.HesapSifresi);
            if (hesap is null)
            {
                model.TumHizmetler = await AktifHizmetlerAsync(model.SeciliHizmetIdler);
                return View(model);
            }
            vet.KullaniciId = hesap.Id;
        }

        await Db.SaveChangesAsync();
        Basari($"{vet.AdSoyad} güncellendi.");
        return RedirectToAction(nameof(Details), new { id });
    }

    [Authorize(Roles = Roller.Admin)]
    public async Task<IActionResult> Delete(int id)
    {
        var vet = await Db.Veterinerler.AsNoTracking().FirstOrDefaultAsync(v => v.Id == id);
        if (vet is null) return NotFound();
        ViewBag.RandevuSayisi = await Db.Randevular.CountAsync(r => r.VeterinerId == id);
        return View(vet);
    }

    [HttpPost, ActionName("Delete"), ValidateAntiForgeryToken, Authorize(Roles = Roller.Admin)]
    public async Task<IActionResult> DeleteConfirmed(int id)
    {
        var vet = await Db.Veterinerler.Include(v => v.Hizmetler).FirstOrDefaultAsync(v => v.Id == id);
        if (vet is null) return NotFound();

        if (await Db.Randevular.AnyAsync(r => r.VeterinerId == id))
        {
            vet.Aktif = false;
            await Db.SaveChangesAsync();
            Hata($"{vet.AdSoyad} adına kayıtlı randevular olduğu için silinemedi; pasif duruma alındı.");
            return RedirectToAction(nameof(Index));
        }

        var kullaniciId = vet.KullaniciId;
        Db.Veterinerler.Remove(vet);
        await Db.SaveChangesAsync();

        if (kullaniciId != null && await _userManager.FindByIdAsync(kullaniciId) is { } hesap)
            await _userManager.RemoveFromRoleAsync(hesap, Roller.Veteriner);

        Basari($"{vet.AdSoyad} silindi.");
        return RedirectToAction(nameof(Index));
    }

    // ---- Çalışma saatleri (müsaitlik) ----

    [HttpPost, ValidateAntiForgeryToken, Authorize(Roles = Roller.Admin)]
    public async Task<IActionResult> CalismaSaatiEkle(int veterinerId, DayOfWeek gun, TimeOnly baslangicSaati, TimeOnly bitisSaati)
    {
        if (!await Db.Veterinerler.AnyAsync(v => v.Id == veterinerId)) return NotFound();

        if (bitisSaati <= baslangicSaati)
        {
            Hata("Bitiş saati başlangıç saatinden sonra olmalıdır.");
        }
        else if (await Db.CalismaSaatleri.AnyAsync(c => c.VeterinerId == veterinerId && c.Gun == gun
                     && c.BaslangicSaati < bitisSaati && baslangicSaati < c.BitisSaati))
        {
            Hata($"{gun.GunAdi()} günü için bu saatlerle çakışan bir çalışma aralığı zaten var.");
        }
        else
        {
            Db.CalismaSaatleri.Add(new CalismaSaati { VeterinerId = veterinerId, Gun = gun, BaslangicSaati = baslangicSaati, BitisSaati = bitisSaati });
            await Db.SaveChangesAsync();
            Basari($"{gun.GunAdi()} {baslangicSaati:HH\\:mm}-{bitisSaati:HH\\:mm} çalışma saati eklendi.");
        }
        return RedirectToAction(nameof(Details), new { id = veterinerId });
    }

    [HttpPost, ValidateAntiForgeryToken, Authorize(Roles = Roller.Admin)]
    public async Task<IActionResult> CalismaSaatiSil(int id)
    {
        var saat = await Db.CalismaSaatleri.FindAsync(id);
        if (saat is null) return NotFound();
        Db.CalismaSaatleri.Remove(saat);
        await Db.SaveChangesAsync();
        Basari("Çalışma saati silindi. (Mevcut randevular etkilenmez.)");
        return RedirectToAction(nameof(Details), new { id = saat.VeterinerId });
    }

    // ---- yardımcılar ----

    private Task<List<Hizmet>> AktifHizmetlerAsync(IEnumerable<int>? dahilEt = null)
    {
        var ekler = dahilEt?.ToList() ?? new List<int>();
        return Db.Hizmetler.Where(h => h.Aktif || ekler.Contains(h.Id)).OrderBy(h => h.Ad).AsNoTracking().ToListAsync();
    }

    private void HesapAlanlariniDogrula(VeterinerFormViewModel model)
    {
        if (!string.IsNullOrWhiteSpace(model.HesapSifresi) && string.IsNullOrWhiteSpace(model.Veteriner.Email))
            ModelState.AddModelError("Veteriner.Email", "Giriş hesabı oluşturmak için e-posta zorunludur.");
    }

    private async Task<Kullanici?> HesapOlusturAsync(Veteriner vet, string sifre)
    {
        var email = vet.Email!.Trim();
        var mevcut = await _userManager.FindByEmailAsync(email);
        if (mevcut != null)
        {
            ModelState.AddModelError("Veteriner.Email", "Bu e-posta ile kayıtlı bir kullanıcı zaten var.");
            return null;
        }

        var hesap = new Kullanici { UserName = email, Email = email, EmailConfirmed = true, Ad = vet.Ad, Soyad = vet.Soyad, PhoneNumber = vet.Telefon };
        var sonuc = await _userManager.CreateAsync(hesap, sifre);
        if (!sonuc.Succeeded)
        {
            foreach (var e in sonuc.Errors) ModelState.AddModelError(nameof(VeterinerFormViewModel.HesapSifresi), e.Description);
            return null;
        }
        await _userManager.AddToRoleAsync(hesap, Roller.Veteriner);
        return hesap;
    }
}
