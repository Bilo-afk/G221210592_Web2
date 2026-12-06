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
}
