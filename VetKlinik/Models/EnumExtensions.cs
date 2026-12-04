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

    public static string TL(this decimal tutar) => tutar.ToString("N2", Tr) + " ₺";
}
