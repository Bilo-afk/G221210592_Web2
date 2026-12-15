namespace VetKlinik.Services;

/// <summary>
/// Hayvan fotoğrafı yükleme. Dosya; boyut (en fazla 2 MB), uzantı (jpg, jpeg, png, webp) ve
/// dosyanın ilk baytları (gerçekten JPEG/PNG/WEBP mi) kontrol edildikten sonra rastgele bir adla
/// wwwroot/uploads/hayvanlar klasörüne kaydedilir. Kullanıcının verdiği dosya adı hiç kullanılmaz.
/// Klasör .gitignore'dadır; yüklenen fotoğraflar depoya girmez.
/// </summary>
public class FotografServisi
{
    public const long EnBuyukBoyut = 2 * 1024 * 1024;
    public const string KlasorYolu = "/uploads/hayvanlar/";
    private static readonly string[] Uzantilar = { ".jpg", ".jpeg", ".png", ".webp" };

    private readonly string _klasor;

    public FotografServisi(IWebHostEnvironment env)
    {
        _klasor = Path.Combine(env.WebRootPath, "uploads", "hayvanlar");
    }

    /// <summary>Dosyayı doğrular; geçersizse kullanıcıya gösterilecek hata mesajını döndürür.</summary>
    public static async Task<string?> DogrulaAsync(IFormFile dosya)
    {
        if (dosya.Length == 0) return "Seçilen dosya boş.";
        if (dosya.Length > EnBuyukBoyut) return "Fotoğraf en fazla 2 MB olabilir.";

        var uzanti = Path.GetExtension(dosya.FileName).ToLowerInvariant();
        if (!Uzantilar.Contains(uzanti)) return "Yalnızca JPG, PNG veya WEBP fotoğraf yüklenebilir.";

        // İçerik kontrolü: uzantısı değiştirilmiş başka bir dosya kabul edilmez.
        var bas = new byte[12];
        await using (var akis = dosya.OpenReadStream())
            _ = await akis.ReadAtLeastAsync(bas, bas.Length, throwOnEndOfStream: false);
        var jpeg = bas[0] == 0xFF && bas[1] == 0xD8 && bas[2] == 0xFF;
        var png = bas[0] == 0x89 && bas[1] == 0x50 && bas[2] == 0x4E && bas[3] == 0x47;
        var webp = bas[0] == 'R' && bas[1] == 'I' && bas[2] == 'F' && bas[3] == 'F'
                   && bas[8] == 'W' && bas[9] == 'E' && bas[10] == 'B' && bas[11] == 'P';
        return jpeg || png || webp ? null : "Dosya geçerli bir fotoğraf değil.";
    }

    /// <summary>Doğrulanmış dosyayı rastgele adla kaydeder ve site içi yolunu döndürür.</summary>
    public async Task<string> KaydetAsync(IFormFile dosya)
    {
        Directory.CreateDirectory(_klasor);
        var ad = $"{Guid.NewGuid():N}{Path.GetExtension(dosya.FileName).ToLowerInvariant()}";
        await using (var hedef = File.Create(Path.Combine(_klasor, ad)))
            await dosya.CopyToAsync(hedef);
        return KlasorYolu + ad;
    }

    /// <summary>Daha önce yüklenmiş fotoğrafı siler (yalnızca uploads/hayvanlar içindeki dosyalar).</summary>
    public void Sil(string? yol)
    {
        if (string.IsNullOrEmpty(yol) || !yol.StartsWith(KlasorYolu, StringComparison.Ordinal)) return;
        var ad = Path.GetFileName(yol); // klasör dışına çıkmayı (../) engeller
        var tam = Path.Combine(_klasor, ad);
        if (File.Exists(tam)) File.Delete(tam);
    }
}
