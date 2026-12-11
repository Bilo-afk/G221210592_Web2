using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using VetKlinik.Data;
using VetKlinik.Models;
using VetKlinik.ViewModels;

namespace VetKlinik.Controllers;

/// <summary>
/// Yönetim paneli ana sayfası (/Admin). Yalnızca Admin rolü erişebilir;
/// admin giriş yaptığında doğrudan buraya yönlendirilir.
/// </summary>
[Authorize(Roles = Roller.Admin)]
public class AdminController : KlinikController
{
    private readonly UserManager<Kullanici> _userManager;

    public AdminController(AppDbContext db, UserManager<Kullanici> userManager) : base(db) => _userManager = userManager;

    public async Task<IActionResult> Index()
    {
        var simdi = DateTime.Now;
        var bugun = DateTime.Today;
        var yarin = bugun.AddDays(1);
        var ayBasi = new DateTime(bugun.Year, bugun.Month, 1);

        var randevular = Db.Randevular
            .Include(r => r.Hayvan).ThenInclude(h => h!.Sahip)
            .Include(r => r.Veteriner)
            .Include(r => r.Hizmet)
            .AsNoTracking();

        // Bugünkü program: iptal/red dışındaki tüm randevular
        var bugunku = await randevular
            .Where(r => r.BaslangicZamani >= bugun && r.BaslangicZamani < yarin
                        && r.Durum != RandevuDurumu.IptalEdildi && r.Durum != RandevuDurumu.Reddedildi)
            .OrderBy(r => r.BaslangicZamani)
            .ToListAsync();

        var bekleyenSorgu = randevular.Where(r => r.Durum == RandevuDurumu.Bekliyor && r.BaslangicZamani > simdi);

        // SQLite decimal toplamayı sunucuda yapamaz; tutarlar belleğe alınıp toplanır.
        var ayCirosu = (await Db.Randevular
            .Where(r => r.Durum == RandevuDurumu.Tamamlandi && r.BaslangicZamani >= ayBasi && r.BaslangicZamani < yarin)
            .Select(r => r.Ucret)
            .ToListAsync()).Sum();

        // Önümüzdeki 7 günün doluluğu (iptal/red hariç)
        var haftaSonu = bugun.AddDays(7);
        var haftaTarihleri = await Db.Randevular
            .Where(r => r.BaslangicZamani >= bugun && r.BaslangicZamani < haftaSonu
                        && r.Durum != RandevuDurumu.IptalEdildi && r.Durum != RandevuDurumu.Reddedildi)
            .Select(r => r.BaslangicZamani)
            .ToListAsync();
        var haftalik = Enumerable.Range(0, 7)
            .Select(i => bugun.AddDays(i))
            .Select(g => new GunlukSayi(g, haftaTarihleri.Count(t => t.Date == g)))
            .ToList();

        var model = new AdminPanelViewModel
        {
            BugunkuRandevular = bugunku,
            BekleyenSayisi = await bekleyenSorgu.CountAsync(),
            Bekleyenler = await bekleyenSorgu.OrderBy(r => r.BaslangicZamani).Take(5).ToListAsync(),
            TamamlanacakSayisi = await Db.Randevular.CountAsync(r => r.Durum == RandevuDurumu.Onaylandi && r.BaslangicZamani <= simdi),
            UyeSayisi = (await _userManager.GetUsersInRoleAsync(Roller.Uye)).Count,
            HayvanSayisi = await Db.Hayvanlar.CountAsync(),
            AktifVeterinerSayisi = await Db.Veterinerler.CountAsync(v => v.Aktif),
            AktifHizmetSayisi = await Db.Hizmetler.CountAsync(h => h.Aktif),
            AyCirosu = ayCirosu,
            Haftalik = haftalik,
            Veterinerler = await Db.Veterinerler.AsNoTracking().Where(v => v.Aktif).OrderBy(v => v.Ad).ToListAsync()
        };
        return View(model);
    }

    /// <summary>Tüm hesaplar ve rolleri. rol: Admin / Veteriner / Uye (boşsa hepsi).</summary>
    public async Task<IActionResult> Kullanicilar(string? rol = null)
    {
        var liste = new List<KullaniciSatiri>();
        foreach (var r in new[] { Roller.Admin, Roller.Veteriner, Roller.Uye })
            foreach (var k in await _userManager.GetUsersInRoleAsync(r))
                liste.Add(new KullaniciSatiri(k, r));

        ViewBag.Sayilar = liste.GroupBy(s => s.Rol).ToDictionary(g => g.Key, g => g.Count());
        ViewBag.Toplam = liste.Count;
        ViewBag.Rol = rol;
        ViewBag.BenimId = KullaniciId;

        if (!string.IsNullOrEmpty(rol)) liste = liste.Where(s => s.Rol == rol).ToList();
        return View(liste.OrderBy(s => s.Rol == Roller.Admin ? 0 : s.Rol == Roller.Veteriner ? 1 : 2)
                         .ThenByDescending(s => s.Kullanici.KayitTarihi).ToList());
    }

    [HttpGet]
    public IActionResult YoneticiEkle() => View(new KayitViewModel());

    /// <summary>Yeni "Admin" rolünde hesap oluşturur (yalnızca mevcut bir admin yapabilir).</summary>
    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> YoneticiEkle(KayitViewModel model)
    {
        if (!ModelState.IsValid) return View(model);

        var email = model.Email.Trim();
        if (await _userManager.FindByEmailAsync(email) is not null)
        {
            ModelState.AddModelError(nameof(model.Email), "Bu e-posta ile kayıtlı bir kullanıcı zaten var.");
            return View(model);
        }

        var hesap = new Kullanici
        {
            UserName = email, Email = email, EmailConfirmed = true,
            Ad = model.Ad.Trim(), Soyad = model.Soyad.Trim(), PhoneNumber = model.Telefon
        };
        var sonuc = await _userManager.CreateAsync(hesap, model.Sifre);
        if (!sonuc.Succeeded)
        {
            foreach (var e in sonuc.Errors) ModelState.AddModelError(nameof(model.Sifre), e.Description);
            return View(model);
        }
        await _userManager.AddToRoleAsync(hesap, Roller.Admin);

        Basari($"{hesap.AdSoyad} yönetici olarak eklendi. {email} adresiyle giriş yapabilir.");
        return RedirectToAction(nameof(Kullanicilar), new { rol = Roller.Admin });
    }
}
