using System.Diagnostics;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using VetKlinik.Data;
using VetKlinik.Models;

namespace VetKlinik.Controllers;

public class HomeController : KlinikController
{
    public HomeController(AppDbContext db) : base(db) { }

    public async Task<IActionResult> Index()
    {
        ViewBag.Hizmetler = await Db.Hizmetler.Where(h => h.Aktif).OrderBy(h => h.Ucret).AsNoTracking().ToListAsync();
        ViewBag.Veterinerler = await Db.Veterinerler.Include(v => v.Hizmetler.Where(h => h.Aktif))
            .Include(v => v.CalismaSaatleri)
            .Where(v => v.Aktif).OrderBy(v => v.Ad).AsNoTracking().ToListAsync();
        ViewBag.HayvanSayisi = await Db.Hayvanlar.CountAsync();
        ViewBag.TamamlananRandevu = await Db.Randevular.CountAsync(r => r.Durum == RandevuDurumu.Tamamlandi);

        if (User.Identity?.IsAuthenticated == true && !AdminMi && !VeterinerMi)
        {
            var simdi = DateTime.Now;
            ViewBag.SiradakiRandevular = await Db.Randevular
                .Include(r => r.Hayvan).Include(r => r.Veteriner).Include(r => r.Hizmet)
                .Where(r => r.Hayvan!.SahipId == KullaniciId && r.BaslangicZamani >= simdi
                            && (r.Durum == RandevuDurumu.Bekliyor || r.Durum == RandevuDurumu.Onaylandi))
                .OrderBy(r => r.BaslangicZamani).Take(3).AsNoTracking().ToListAsync();
        }
        return View();
    }

    [ResponseCache(Duration = 0, Location = ResponseCacheLocation.None, NoStore = true)]
    public IActionResult Error() =>
        View(new ErrorViewModel { RequestId = Activity.Current?.Id ?? HttpContext.TraceIdentifier });
}
