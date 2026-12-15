using System.Globalization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Localization;
using Microsoft.EntityFrameworkCore;
using VetKlinik.Data;
using VetKlinik.Mcp;
using VetKlinik.Models;
using VetKlinik.Services;

var builder = WebApplication.CreateBuilder(args);

// ---- Veritabanı (SQLite, Code First) ----
builder.Services.AddDbContext<AppDbContext>(options =>
    options.UseSqlite(builder.Configuration.GetConnectionString("Varsayilan")));

// ---- Kimlik doğrulama (ASP.NET Core Identity + roller) ----
builder.Services
    .AddIdentity<Kullanici, IdentityRole>(options =>
    {
        // Ders gereği admin şifresi "sau" olduğu için şifre kuralları gevşetildi.
        options.Password.RequiredLength = 3;
        options.Password.RequireDigit = false;
        options.Password.RequireLowercase = false;
        options.Password.RequireUppercase = false;
        options.Password.RequireNonAlphanumeric = false;
        options.User.RequireUniqueEmail = true;
        options.SignIn.RequireConfirmedAccount = false;
    })
    .AddEntityFrameworkStores<AppDbContext>()
    .AddErrorDescriber<TurkceIdentityHatalari>()
    .AddDefaultTokenProviders();

builder.Services.ConfigureApplicationCookie(options =>
{
    options.LoginPath = "/Hesap/Giris";
    options.LogoutPath = "/Hesap/Cikis";
    options.AccessDeniedPath = "/Hesap/ErisimEngellendi";
    options.ExpireTimeSpan = TimeSpan.FromHours(8);
    options.SlidingExpiration = true;

    // REST API isteklerinde giriş sayfasına yönlendirmek yerine 401/403 dön.
    options.Events.OnRedirectToLogin = ctx =>
    {
        if (ctx.Request.Path.StartsWithSegments("/api")) ctx.Response.StatusCode = StatusCodes.Status401Unauthorized;
        else ctx.Response.Redirect(ctx.RedirectUri);
        return Task.CompletedTask;
    };
    options.Events.OnRedirectToAccessDenied = ctx =>
    {
        if (ctx.Request.Path.StartsWithSegments("/api")) ctx.Response.StatusCode = StatusCodes.Status403Forbidden;
        else ctx.Response.Redirect(ctx.RedirectUri);
        return Task.CompletedTask;
    };
});

builder.Services.AddScoped<RandevuServisi>();
builder.Services.AddSingleton<FotografServisi>(); // hayvan fotoğrafı yükleme (wwwroot/uploads/hayvanlar)
builder.Services.AddHttpContextAccessor(); // MCP araçları çağıran kullanıcıyı buradan okur
builder.Services.AddControllersWithViews();

// ---- MCP sunucusu (yapay zekâ asistanları için araçlar) ----
builder.Services
    .AddMcpServer(options =>
    {
        options.ServerInfo = new() { Name = "VetKlinik", Version = "1.0.0" };
    })
    .WithHttpTransport(options => options.Stateless = true)
    .WithToolsFromAssembly();

var app = builder.Build();

// ---- Türkçe kültür ----
// Tarih/gün adları Türkçe; ondalık ayırıcı nokta (HTML number input'ları "150.50" gönderir,
// standart tr-TR'de nokta binlik ayırıcı olduğu için 15050 olarak okunurdu).
var trKultur = (CultureInfo)CultureInfo.GetCultureInfo("tr-TR").Clone();
trKultur.NumberFormat.NumberDecimalSeparator = ".";
trKultur.NumberFormat.NumberGroupSeparator = ",";
trKultur.NumberFormat.CurrencyDecimalSeparator = ".";
trKultur.NumberFormat.CurrencyGroupSeparator = ",";
app.UseRequestLocalization(new RequestLocalizationOptions
{
    DefaultRequestCulture = new RequestCulture(trKultur),
    SupportedCultures = new[] { trKultur },
    SupportedUICultures = new[] { trKultur },
    RequestCultureProviders = new List<IRequestCultureProvider>()
});

if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Home/Error");
    app.UseHsts();
    app.UseHttpsRedirection();
}

app.UseStaticFiles();
app.UseRouting();
app.UseAuthentication();
app.UseAuthorization();

// MCP uç noktası kişisel anahtarla korunur (X-Api-Key başlığı veya Authorization: Bearer <anahtar>).
// Anahtar kullanıcıya aittir; istek o kullanıcı ve rolleri adına çalışır (Mcp/McpKimlik.cs).
// Depoda paylaşılan bir anahtar tutulmaz; her kullanıcı anahtarını "Hesabım → MCP Anahtarı" sayfasından oluşturur.
app.UseWhen(ctx => ctx.Request.Path.StartsWithSegments("/mcp"),
    mcp => mcp.Use((ctx, next) => McpKimlik.DogrulaAsync(ctx, () => next())));

app.MapControllerRoute(
    name: "default",
    pattern: "{controller=Home}/{action=Index}/{id?}");
app.MapMcp("/mcp");

await DbSeeder.SeedAsync(app.Services);

app.Run();
