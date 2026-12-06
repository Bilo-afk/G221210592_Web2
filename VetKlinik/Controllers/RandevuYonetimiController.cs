using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using VetKlinik.Data;
using VetKlinik.Models;
using VetKlinik.Services;

namespace VetKlinik.Controllers;

/// <summary>
/// Randevu durum yönetimi: onay bekleyenler kuyruğu, onaylama, reddetme, tamamlama ve iptal.
/// Geçiş kuralları RandevuServisi.GecisGecerliMi içinde tanımlıdır.
/// </summary>
[Authorize]
public class RandevuYonetimiController : KlinikController
{
    private readonly RandevuServisi _servis;

    public RandevuYonetimiController(AppDbContext db, RandevuServisi servis) : base(db) => _servis = servis;

    /// <summary>Admin: tüm bekleyen randevular. Veteriner: sadece kendisine gelen talepler + bugünkü program.</summary>
    [Authorize(Roles = Roller.AdminVeyaVeteriner)]
    public async Task<IActionResult> Index()
    {
        var sorgu = Db.Randevular
            .Include(r => r.Hayvan).ThenInclude(h => h!.Sahip)
            .Include(r => r.Veteriner)
            .Include(r => r.Hizmet)
            .AsNoTracking();

        if (!AdminMi)
        {
            var benimId = await BenimVeterinerIdAsync();
            sorgu = sorgu.Where(r => r.VeterinerId == benimId);
        }

        var simdi = DateTime.Now;
        var bugun = DateTime.Today;

        ViewBag.Bugun = await sorgu
            .Where(r => r.BaslangicZamani >= bugun && r.BaslangicZamani < bugun.AddDays(1)
                        && (r.Durum == RandevuDurumu.Onaylandi || r.Durum == RandevuDurumu.Tamamlandi))
            .OrderBy(r => r.BaslangicZamani)
            .ToListAsync();

        // Başlamış ama hâlâ "Onaylandı" duran randevular: tamamlandı olarak işaretlenmeyi bekliyor.
        ViewBag.TamamlanacakSayisi = await sorgu.CountAsync(r => r.Durum == RandevuDurumu.Onaylandi && r.BaslangicZamani <= simdi);

        var bekleyenler = await sorgu
            .Where(r => r.Durum == RandevuDurumu.Bekliyor && r.BaslangicZamani > simdi)
            .OrderBy(r => r.BaslangicZamani)
            .ToListAsync();
        return View(bekleyenler);
    }

    [HttpPost, ValidateAntiForgeryToken, Authorize(Roles = Roller.AdminVeyaVeteriner)]
    public Task<IActionResult> Onayla(int id) => PersonelIslemiAsync(id, RandevuDurumu.Onaylandi);

    [HttpPost, ValidateAntiForgeryToken, Authorize(Roles = Roller.AdminVeyaVeteriner)]
    public Task<IActionResult> Reddet(int id) => PersonelIslemiAsync(id, RandevuDurumu.Reddedildi);

    [HttpPost, ValidateAntiForgeryToken, Authorize(Roles = Roller.AdminVeyaVeteriner)]
    public Task<IActionResult> Tamamla(int id) => PersonelIslemiAsync(id, RandevuDurumu.Tamamlandi);

    /// <summary>Üye kendi randevusunu başlamadan önce iptal edebilir; admin ve ilgili veteriner de iptal edebilir.</summary>
    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Iptal(int id)
    {
        var randevu = await Db.Randevular.Include(r => r.Hayvan).AsNoTracking().FirstOrDefaultAsync(r => r.Id == id);
        if (randevu is null) return NotFound();

        var sahibi = randevu.Hayvan?.SahipId == KullaniciId;
        if (sahibi && randevu.BaslangicZamani <= DateTime.Now)
        {
            Hata("Başlamış veya geçmiş bir randevu iptal edilemez.");
            return Geri(id);
        }
        if (!sahibi && !await PersonelYetkiliMiAsync(randevu)) return Forbid();
        return await DurumuGuncelleAsync(id, RandevuDurumu.IptalEdildi);
    }

    private async Task<IActionResult> PersonelIslemiAsync(int id, RandevuDurumu yeniDurum)
    {
        var randevu = await Db.Randevular.AsNoTracking().FirstOrDefaultAsync(r => r.Id == id);
        if (randevu is null) return NotFound();
        if (!await PersonelYetkiliMiAsync(randevu)) return Forbid();
        return await DurumuGuncelleAsync(id, yeniDurum);
    }

    /// <summary>Admin her randevuyu, veteriner sadece kendi randevusunu yönetebilir.</summary>
    private async Task<bool> PersonelYetkiliMiAsync(Randevu r) =>
        AdminMi || (VeterinerMi && r.VeterinerId == await BenimVeterinerIdAsync());

    private async Task<IActionResult> DurumuGuncelleAsync(int id, RandevuDurumu yeniDurum)
    {
        var sonuc = await _servis.DurumDegistirAsync(id, yeniDurum);
        if (sonuc.Basarili) Basari(sonuc.Mesaj); else Hata(sonuc.Mesaj);
        return Geri(id);
    }

    /// <summary>İşlemin yapıldığı sayfaya geri dön (yalnızca site içi adresler).</summary>
    private IActionResult Geri(int id)
    {
        var donus = Request.Headers.Referer.ToString();
        if (Uri.TryCreate(donus, UriKind.Absolute, out var uri) && Url.IsLocalUrl(uri.PathAndQuery)
            && uri.Host == Request.Host.Host)
            return Redirect(uri.PathAndQuery);
        return RedirectToAction("Details", "Randevular", new { id });
    }
}
