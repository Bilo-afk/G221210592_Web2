using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using VetKlinik.Models;
using VetKlinik.ViewModels;

namespace VetKlinik.Controllers;

public class HesapController : Controller
{
    private readonly UserManager<Kullanici> _userManager;
    private readonly SignInManager<Kullanici> _signInManager;

    public HesapController(UserManager<Kullanici> userManager, SignInManager<Kullanici> signInManager)
    {
        _userManager = userManager;
        _signInManager = signInManager;
    }

    [HttpGet]
    public IActionResult Giris(string? returnUrl = null)
    {
        if (User.Identity?.IsAuthenticated == true) return RedirectToAction("Index", "Home");
        return View(new GirisViewModel { ReturnUrl = returnUrl });
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Giris(GirisViewModel model)
    {
        if (!ModelState.IsValid) return View(model);

        var sonuc = await _signInManager.PasswordSignInAsync(model.Email.Trim(), model.Sifre, model.BeniHatirla, lockoutOnFailure: false);
        if (!sonuc.Succeeded)
        {
            ModelState.AddModelError(string.Empty, "E-posta veya şifre hatalı.");
            return View(model);
        }

        if (!string.IsNullOrEmpty(model.ReturnUrl) && Url.IsLocalUrl(model.ReturnUrl))
            return Redirect(model.ReturnUrl);

        // Admin doğrudan yönetim paneline gider
        var kullanici = await _userManager.FindByEmailAsync(model.Email.Trim());
        if (kullanici is not null && await _userManager.IsInRoleAsync(kullanici, Roller.Admin))
            return RedirectToAction("Index", "Admin");
        return RedirectToAction("Index", "Home");
    }

    [HttpGet]
    public IActionResult Kayit()
    {
        if (User.Identity?.IsAuthenticated == true) return RedirectToAction("Index", "Home");
        return View(new KayitViewModel());
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Kayit(KayitViewModel model)
    {
        if (!ModelState.IsValid) return View(model);

        var kullanici = new Kullanici
        {
            UserName = model.Email.Trim(),
            Email = model.Email.Trim(),
            Ad = model.Ad.Trim(),
            Soyad = model.Soyad.Trim(),
            PhoneNumber = model.Telefon,
            EmailConfirmed = true
        };
        var sonuc = await _userManager.CreateAsync(kullanici, model.Sifre);
        if (!sonuc.Succeeded)
        {
            foreach (var hata in sonuc.Errors)
                ModelState.AddModelError(string.Empty, hata.Description);
            return View(model);
        }

        await _userManager.AddToRoleAsync(kullanici, Roller.Uye);
        await _signInManager.SignInAsync(kullanici, isPersistent: false);
        TempData["Basari"] = $"Hoş geldiniz {kullanici.Ad}! Şimdi evcil hayvanınızı ekleyip randevu alabilirsiniz.";
        return RedirectToAction("Create", "Hayvanlar");
    }

    [HttpPost, ValidateAntiForgeryToken, Authorize]
    public async Task<IActionResult> Cikis()
    {
        await _signInManager.SignOutAsync();
        return RedirectToAction("Index", "Home");
    }

    public IActionResult ErisimEngellendi() => View();

    // ---------------- Kişisel MCP anahtarı ----------------

    /// <summary>Kullanıcının MCP anahtarı durumu ve yapay zekâ istemcisine bağlanma bilgileri.</summary>
    [HttpGet, Authorize]
    public async Task<IActionResult> McpAnahtari()
    {
        var kullanici = await _userManager.GetUserAsync(User);
        if (kullanici is null) return Challenge();
        ViewBag.AnahtarVar = kullanici.McpAnahtarHash is not null;
        ViewBag.Tarih = kullanici.McpAnahtarTarihi;
        ViewBag.YeniAnahtar = TempData["YeniMcpAnahtari"] as string; // yalnızca oluşturulduğu istekte gösterilir
        ViewBag.McpAdresi = $"{Request.Scheme}://{Request.Host}/mcp";
        return View();
    }

    /// <summary>Yeni anahtar üretir; eski anahtar (varsa) hemen geçersiz olur. Veritabanına yalnızca özeti yazılır.</summary>
    [HttpPost, ValidateAntiForgeryToken, Authorize]
    public async Task<IActionResult> McpAnahtariOlustur()
    {
        var kullanici = await _userManager.GetUserAsync(User);
        if (kullanici is null) return Challenge();

        var anahtar = Mcp.McpKimlik.YeniAnahtar();
        kullanici.McpAnahtarHash = Mcp.McpKimlik.Ozet(anahtar);
        kullanici.McpAnahtarTarihi = DateTime.Now;
        await _userManager.UpdateAsync(kullanici);

        TempData["YeniMcpAnahtari"] = anahtar;
        return RedirectToAction(nameof(McpAnahtari));
    }

    [HttpPost, ValidateAntiForgeryToken, Authorize]
    public async Task<IActionResult> McpAnahtariSil()
    {
        var kullanici = await _userManager.GetUserAsync(User);
        if (kullanici is null) return Challenge();
        kullanici.McpAnahtarHash = null;
        kullanici.McpAnahtarTarihi = null;
        await _userManager.UpdateAsync(kullanici);
        TempData["Basari"] = "MCP anahtarınız iptal edildi.";
        return RedirectToAction(nameof(McpAnahtari));
    }
}
