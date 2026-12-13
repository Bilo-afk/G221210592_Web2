using System.Security.Claims;
using System.Security.Cryptography;
using System.Text;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using VetKlinik.Data;
using VetKlinik.Models;

namespace VetKlinik.Mcp;

/// <summary>
/// MCP uç noktası için kişisel anahtarla kimlik doğrulama.
/// Her kullanıcı "Hesabım → MCP Anahtarı" sayfasından kendi anahtarını oluşturur; veritabanında yalnızca
/// SHA-256 özeti tutulur. /mcp isteği bu anahtarla gelince istek o kullanıcı (ve rolleri) adına çalışır,
/// böylece araçlar yalnızca o kullanıcının görebileceği veriyi döndürür.
/// </summary>
public static class McpKimlik
{
    public const string KimlikTuru = "McpAnahtari";

    /// <summary>Yeni rastgele anahtar: "vk_" + 32 bayt (URL güvenli Base64).</summary>
    public static string YeniAnahtar() =>
        "vk_" + Convert.ToBase64String(RandomNumberGenerator.GetBytes(32)).TrimEnd('=').Replace('+', '-').Replace('/', '_');

    public static string Ozet(string anahtar) =>
        Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(anahtar))).ToLowerInvariant();

    /// <summary>İstekteki anahtarı okur: X-Api-Key başlığı veya Authorization: Bearer &lt;anahtar&gt;.</summary>
    public static string? IstektenAnahtar(HttpRequest istek)
    {
        var anahtar = istek.Headers["X-Api-Key"].FirstOrDefault();
        if (string.IsNullOrWhiteSpace(anahtar))
        {
            var yetki = istek.Headers.Authorization.FirstOrDefault();
            if (yetki?.StartsWith("Bearer ", StringComparison.OrdinalIgnoreCase) == true) anahtar = yetki[7..];
        }
        return string.IsNullOrWhiteSpace(anahtar) ? null : anahtar.Trim();
    }

    /// <summary>/mcp isteklerini anahtar sahibi kullanıcı adına doğrular; geçersizse 401 döner.</summary>
    public static async Task DogrulaAsync(HttpContext ctx, Func<Task> sonraki)
    {
        var anahtar = IstektenAnahtar(ctx.Request);
        Kullanici? kullanici = null;
        if (anahtar is not null)
        {
            var ozet = Ozet(anahtar);
            var db = ctx.RequestServices.GetRequiredService<AppDbContext>();
            kullanici = await db.Users.AsNoTracking().FirstOrDefaultAsync(k => k.McpAnahtarHash == ozet);
        }

        if (kullanici is null)
        {
            ctx.Response.StatusCode = StatusCodes.Status401Unauthorized;
            await ctx.Response.WriteAsync("Geçersiz veya eksik MCP anahtarı. Anahtarınızı VetKlinik'te Hesabım → MCP Anahtarı sayfasından oluşturun.");
            return;
        }

        var userManager = ctx.RequestServices.GetRequiredService<UserManager<Kullanici>>();
        var talepler = new List<Claim>
        {
            new(ClaimTypes.NameIdentifier, kullanici.Id),
            new(ClaimTypes.Name, kullanici.Email ?? kullanici.UserName ?? kullanici.Id)
        };
        talepler.AddRange((await userManager.GetRolesAsync(kullanici)).Select(r => new Claim(ClaimTypes.Role, r)));
        ctx.User = new ClaimsPrincipal(new ClaimsIdentity(talepler, KimlikTuru));

        await sonraki();
    }
}

/// <summary>Bir MCP aracını çağıran kullanıcı: Id, rolü ve (veteriner ise) veteriner kaydının Id'si.</summary>
public sealed record McpKullanici(string Id, bool Admin, bool Veteriner, int? VeterinerId)
{
    public bool Uye => !Admin && !Veteriner;

    public static async Task<McpKullanici> GetirAsync(IHttpContextAccessor erisim, AppDbContext db)
    {
        var user = erisim.HttpContext?.User
                   ?? throw new InvalidOperationException("MCP isteği için kullanıcı bulunamadı.");
        var id = user.FindFirstValue(ClaimTypes.NameIdentifier)
                 ?? throw new InvalidOperationException("MCP isteği doğrulanmamış.");
        var admin = user.IsInRole(Roller.Admin);
        var vet = user.IsInRole(Roller.Veteriner);
        int? vetId = vet
            ? await db.Veterinerler.Where(v => v.KullaniciId == id).Select(v => (int?)v.Id).FirstOrDefaultAsync()
            : null;
        return new McpKullanici(id, admin, vet, vetId);
    }
}
