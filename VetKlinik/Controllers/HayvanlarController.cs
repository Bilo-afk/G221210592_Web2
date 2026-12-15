using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using VetKlinik.Data;
using VetKlinik.Models;
using VetKlinik.Services;

namespace VetKlinik.Controllers;

[Authorize]
public class HayvanlarController : KlinikController
{
    private readonly FotografServisi _foto;

    public HayvanlarController(AppDbContext db, FotografServisi foto) : base(db) => _foto = foto;

    /// <summary>İsteğe bağlı fotoğrafı doğrular; hata varsa ModelState'e "foto" alanı için ekler.</summary>
    private async Task FotografiDogrulaAsync(IFormFile? foto)
    {
        if (foto is null) return;
        var hata = await FotografServisi.DogrulaAsync(foto);
        if (hata is not null) ModelState.AddModelError("foto", hata);
    }

    /// <summary>Üye kendi hayvanlarını, admin ve veterinerler tüm hayvanları görür.</summary>
    public async Task<IActionResult> Index(string? arama)
    {
        var sorgu = Db.Hayvanlar.Include(h => h.Sahip).AsNoTracking();
        if (!AdminMi && !VeterinerMi)
            sorgu = sorgu.Where(h => h.SahipId == KullaniciId);

        if (!string.IsNullOrWhiteSpace(arama))
        {
            var a = arama.Trim().ToLower();
            sorgu = sorgu.Where(h => h.Ad.ToLower().Contains(a) || h.Tur.ToLower().Contains(a)
                                     || (h.Irk != null && h.Irk.ToLower().Contains(a))
                                     || (h.Sahip!.Ad + " " + h.Sahip.Soyad).ToLower().Contains(a));
        }

        ViewBag.Arama = arama;
        return View(await sorgu.OrderBy(h => h.Ad).ToListAsync());
    }

    public async Task<IActionResult> Details(int id)
    {
        var hayvan = await Db.Hayvanlar
            .Include(h => h.Sahip)
            .Include(h => h.AsiKayitlari).ThenInclude(a => a.Veteriner)
            .Include(h => h.Randevular).ThenInclude(r => r.Veteriner)
            .Include(h => h.Randevular).ThenInclude(r => r.Hizmet)
            .AsNoTracking()
            .FirstOrDefaultAsync(h => h.Id == id);
        if (hayvan is null) return NotFound();
        if (!HayvanaErisebilir(hayvan)) return Forbid();

        ViewBag.Duzenleyebilir = HayvaniDuzenleyebilir(hayvan);
        return View(hayvan);
    }

    [Authorize(Roles = Roller.Uye + "," + Roller.Admin)]
    public async Task<IActionResult> Create()
    {
        await SahipListesiAsync();
        return View(new Hayvan());
    }

    [HttpPost, ValidateAntiForgeryToken, Authorize(Roles = Roller.Uye + "," + Roller.Admin)]
    [RequestSizeLimit(5 * 1024 * 1024)]
    public async Task<IActionResult> Create([Bind("Ad,Tur,Irk,Cinsiyet,DogumTarihi,Kilo,Notlar")] Hayvan hayvan, string? sahipId, IFormFile? foto)
    {
        // Üye her zaman kendisi adına ekler; admin bir üye seçebilir.
        hayvan.SahipId = AdminMi && !string.IsNullOrEmpty(sahipId) ? sahipId : KullaniciId;
        if (AdminMi && !await Db.Users.AnyAsync(u => u.Id == hayvan.SahipId))
            ModelState.AddModelError("sahipId", "Geçerli bir sahip seçiniz.");
        DogumTarihiniDogrula(hayvan);
        await FotografiDogrulaAsync(foto);

        if (!ModelState.IsValid)
        {
            await SahipListesiAsync(hayvan.SahipId);
            return View(hayvan);
        }

        if (foto is not null) hayvan.FotoYolu = await _foto.KaydetAsync(foto);
        Db.Hayvanlar.Add(hayvan);
        await Db.SaveChangesAsync();
        Basari($"{hayvan.Ad} kaydedildi.");
        return RedirectToAction(nameof(Details), new { id = hayvan.Id });
    }

    public async Task<IActionResult> Edit(int id)
    {
        var hayvan = await Db.Hayvanlar.FindAsync(id);
        if (hayvan is null) return NotFound();
        if (!HayvaniDuzenleyebilir(hayvan)) return Forbid();
        return View(hayvan);
    }

    [HttpPost, ValidateAntiForgeryToken]
    [RequestSizeLimit(5 * 1024 * 1024)]
    public async Task<IActionResult> Edit(int id, [Bind("Id,Ad,Tur,Irk,Cinsiyet,DogumTarihi,Kilo,Notlar")] Hayvan model,
        IFormFile? foto, bool fotoKaldir = false)
    {
        if (id != model.Id) return BadRequest();
        var hayvan = await Db.Hayvanlar.FindAsync(id);
        if (hayvan is null) return NotFound();
        if (!HayvaniDuzenleyebilir(hayvan)) return Forbid();

        DogumTarihiniDogrula(model);
        await FotografiDogrulaAsync(foto);
        if (!ModelState.IsValid)
        {
            model.FotoYolu = hayvan.FotoYolu; // formda mevcut fotoğraf görünmeye devam etsin
            return View(model);
        }

        // Yeni fotoğraf eskisinin yerine geçer; "kaldır" işaretliyse hazır görsele dönülür.
        if (foto is not null || fotoKaldir)
        {
            _foto.Sil(hayvan.FotoYolu);
            hayvan.FotoYolu = foto is not null ? await _foto.KaydetAsync(foto) : null;
        }

        hayvan.Ad = model.Ad;
        hayvan.Tur = model.Tur;
        hayvan.Irk = model.Irk;
        hayvan.Cinsiyet = model.Cinsiyet;
        hayvan.DogumTarihi = model.DogumTarihi;
        hayvan.Kilo = model.Kilo;
        hayvan.Notlar = model.Notlar;
        await Db.SaveChangesAsync();
        Basari($"{hayvan.Ad} güncellendi.");
        return RedirectToAction(nameof(Details), new { id });
    }

    public async Task<IActionResult> Delete(int id)
    {
        var hayvan = await Db.Hayvanlar.Include(h => h.Sahip).AsNoTracking().FirstOrDefaultAsync(h => h.Id == id);
        if (hayvan is null) return NotFound();
        if (!HayvaniDuzenleyebilir(hayvan)) return Forbid();
        ViewBag.AktifRandevuSayisi = await Db.Randevular.CountAsync(r => r.HayvanId == id
            && (r.Durum == RandevuDurumu.Bekliyor || r.Durum == RandevuDurumu.Onaylandi) && r.BaslangicZamani > DateTime.Now);
        return View(hayvan);
    }

    [HttpPost, ActionName("Delete"), ValidateAntiForgeryToken]
    public async Task<IActionResult> DeleteConfirmed(int id)
    {
        var hayvan = await Db.Hayvanlar.FindAsync(id);
        if (hayvan is null) return NotFound();
        if (!HayvaniDuzenleyebilir(hayvan)) return Forbid();

        var aktifRandevuVar = await Db.Randevular.AnyAsync(r => r.HayvanId == id
            && (r.Durum == RandevuDurumu.Bekliyor || r.Durum == RandevuDurumu.Onaylandi) && r.BaslangicZamani > DateTime.Now);
        if (aktifRandevuVar)
        {
            Hata($"{hayvan.Ad} için bekleyen/onaylı randevular var. Önce bu randevuları iptal ediniz.");
            return RedirectToAction(nameof(Details), new { id });
        }

        Db.Hayvanlar.Remove(hayvan); // aşı kayıtları ve geçmiş randevular da silinir (cascade)
        await Db.SaveChangesAsync();
        _foto.Sil(hayvan.FotoYolu);
        Basari($"{hayvan.Ad} silindi.");
        return RedirectToAction(nameof(Index));
    }

    private void DogumTarihiniDogrula(Hayvan hayvan)
    {
        if (hayvan.DogumTarihi.HasValue && hayvan.DogumTarihi.Value > DateOnly.FromDateTime(DateTime.Today))
            ModelState.AddModelError(nameof(Hayvan.DogumTarihi), "Doğum tarihi gelecekte olamaz.");
    }

    private async Task SahipListesiAsync(string? secili = null)
    {
        if (!AdminMi) return;
        var uyeRolId = await Db.Roles.Where(r => r.Name == Roller.Uye).Select(r => r.Id).FirstOrDefaultAsync();
        ViewBag.Sahipler = await Db.Users
            .Where(u => Db.UserRoles.Any(ur => ur.UserId == u.Id && ur.RoleId == uyeRolId))
            .OrderBy(u => u.Ad).ThenBy(u => u.Soyad)
            .Select(u => new Microsoft.AspNetCore.Mvc.Rendering.SelectListItem(u.Ad + " " + u.Soyad + " (" + u.Email + ")", u.Id, u.Id == secili))
            .ToListAsync();
    }
}
