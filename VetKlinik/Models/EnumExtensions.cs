using System.ComponentModel.DataAnnotations;
using System.Globalization;
using System.Reflection;

namespace VetKlinik.Models;

public static class EnumExtensions
{
    /// <summary>Enum değerinin [Display(Name)] metnini döndürür (ör. Onaylandi → "Onaylandı").</summary>
    public static string Goster(this Enum deger) =>
        deger.GetType().GetField(deger.ToString())?.GetCustomAttribute<DisplayAttribute>()?.GetName()
        ?? deger.ToString();

    /// <summary>Bootstrap rozet rengi.</summary>
    public static string RozetRengi(this RandevuDurumu durum) => durum switch
    {
        RandevuDurumu.Bekliyor => "warning text-dark",
        RandevuDurumu.Onaylandi => "success",
        RandevuDurumu.Reddedildi => "danger",
        RandevuDurumu.IptalEdildi => "secondary",
        RandevuDurumu.Tamamlandi => "primary",
        _ => "light"
    };

    private static readonly CultureInfo Tr = CultureInfo.GetCultureInfo("tr-TR");

    public static string GunAdi(this DayOfWeek gun) => Tr.DateTimeFormat.GetDayName(gun);

    public static string KisaGunAdi(this DayOfWeek gun) => Tr.DateTimeFormat.GetAbbreviatedDayName(gun);

    /// <summary>Türkiye'deki sırayla haftanın günleri (Pazartesi → Pazar).</summary>
    public static readonly DayOfWeek[] HaftaGunleri =
    {
        DayOfWeek.Monday, DayOfWeek.Tuesday, DayOfWeek.Wednesday, DayOfWeek.Thursday,
        DayOfWeek.Friday, DayOfWeek.Saturday, DayOfWeek.Sunday
    };

    /// <summary>Hayvan türüne göre gösterilecek emoji (kartlarda tür simgesi olarak).</summary>
    public static string TurEmoji(string? tur) => (tur ?? "").Trim().ToLower(Tr) switch
    {
        "kedi" => "🐱",
        "köpek" => "🐶",
        "kuş" => "🐦",
        "balık" => "🐟",
        "tavşan" => "🐰",
        "hamster" => "🐹",
        "sürüngen" or "kaplumbağa" => "🐢",
        _ => "🐾"
    };

    public static string TL(this decimal tutar) => tutar.ToString("N2", Tr) + " ₺";

    private static readonly string[] KediGorselleri = { "hero-kedi.jpg", "hero-gri-kedi.jpg", "hero-yavru-kedi.jpg" };
    private static readonly string[] KopekGorselleri = { "hero-kopek.jpg", "hero-labrador.jpg" };

    /// <summary>
    /// Kedi ve köpekler için temsili fotoğraf (/img/...). Aynı türdeki hayvanlar farklı görünsün diye
    /// Id'ye göre sırayla seçilir. Diğer türlerde null döner (emoji kullanılır).
    /// </summary>
    public static string? TurGorseli(string? tur, int id = 0)
    {
        var liste = (tur ?? "").Trim().ToLower(Tr) switch
        {
            "kedi" => KediGorselleri,
            "köpek" => KopekGorselleri,
            _ => null
        };
        return liste is null ? null : "/img/" + liste[Math.Abs(id) % liste.Length];
    }

    /// <summary>Hizmet adına göre Bootstrap simgesi.</summary>
    public static string HizmetIkonu(string? ad)
    {
        var a = (ad ?? "").ToLower(Tr);
        if (a.Contains("aşı")) return "bi-shield-plus";
        if (a.Contains("diş")) return "bi-stars";
        if (a.Contains("muayene")) return "bi-heart-pulse";
        if (a.Contains("kan") || a.Contains("tahlil")) return "bi-droplet-half";
        if (a.Contains("kısır") || a.Contains("ameliyat")) return "bi-bandaid";
        if (a.Contains("tırnak") || a.Contains("tıraş")) return "bi-scissors";
        return "bi-clipboard2-pulse";
    }

    /// <summary>Hizmet adına göre kart fotoğrafı (wwwroot/img/hizmet/).</summary>
    public static string HizmetGorseli(string? ad)
    {
        var a = (ad ?? "").ToLower(Tr);
        var dosya =
            a.Contains("aşı") ? "asi" :
            a.Contains("diş") ? "dis" :
            a.Contains("muayene") ? "muayene" :
            a.Contains("kan") || a.Contains("tahlil") ? "kan" :
            a.Contains("kısır") || a.Contains("ameliyat") ? "kisirlastirma" :
            a.Contains("tırnak") || a.Contains("tıraş") ? "tirnak" :
            "genel";
        return $"/img/hizmet/{dosya}.jpg";
    }
}
