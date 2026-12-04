using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Identity;

namespace VetKlinik.Models;

/// <summary>Sistem kullanıcısı (Admin, Veteriner veya Üye rolünde).</summary>
public class Kullanici : IdentityUser
{
    [Required, StringLength(50)]
    [Display(Name = "Ad")]
    public string Ad { get; set; } = string.Empty;

    [Required, StringLength(50)]
    [Display(Name = "Soyad")]
    public string Soyad { get; set; } = string.Empty;

    [Display(Name = "Kayıt Tarihi")]
    public DateTime KayitTarihi { get; set; } = DateTime.Now;

    [Display(Name = "Ad Soyad")]
    public string AdSoyad => $"{Ad} {Soyad}";

    /// <summary>Üyenin evcil hayvanları.</summary>
    public ICollection<Hayvan> Hayvanlar { get; set; } = new List<Hayvan>();
}

public static class Roller
{
    public const string Admin = "Admin";
    public const string Veteriner = "Veteriner";
    public const string Uye = "Uye";

    public const string AdminVeyaVeteriner = Admin + "," + Veteriner;
}
