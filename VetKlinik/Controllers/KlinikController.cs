using System.Security.Claims;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using VetKlinik.Data;
using VetKlinik.Models;

namespace VetKlinik.Controllers;

/// <summary>Ortak yardımcılar: giriş yapan kullanıcı, rol kontrolleri, bildirim mesajları.</summary>
public abstract class KlinikController : Controller
{
    protected readonly AppDbContext Db;

    protected KlinikController(AppDbContext db) => Db = db;

    protected string KullaniciId => User.FindFirstValue(ClaimTypes.NameIdentifier) ?? string.Empty;
    protected bool AdminMi => User.IsInRole(Roller.Admin);
    protected bool VeterinerMi => User.IsInRole(Roller.Veteriner);

    /// <summary>Giriş yapan kullanıcı veteriner ise kendi veteriner kaydının Id'si.</summary>
    protected Task<int?> BenimVeterinerIdAsync() =>
        Db.Veterinerler.Where(v => v.KullaniciId == KullaniciId).Select(v => (int?)v.Id).FirstOrDefaultAsync();

    /// <summary>Admin ve veterinerler tüm hayvanları görebilir; üye sadece kendi hayvanlarını.</summary>
    protected bool HayvanaErisebilir(Hayvan hayvan) => AdminMi || VeterinerMi || hayvan.SahipId == KullaniciId;

    /// <summary>Hayvan bilgilerini değiştirme yetkisi: sahibi veya admin.</summary>
    protected bool HayvaniDuzenleyebilir(Hayvan hayvan) => AdminMi || hayvan.SahipId == KullaniciId;

    protected void Basari(string mesaj) => TempData["Basari"] = mesaj;
    protected void Hata(string mesaj) => TempData["Hata"] = mesaj;
}
