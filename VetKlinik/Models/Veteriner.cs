using System.ComponentModel.DataAnnotations;

namespace VetKlinik.Models;

public class Veteriner
{
    public int Id { get; set; }

    [Required(ErrorMessage = "Ad zorunludur.")]
    [StringLength(50)]
    [Display(Name = "Ad")]
    public string Ad { get; set; } = string.Empty;

    [Required(ErrorMessage = "Soyad zorunludur.")]
    [StringLength(50)]
    [Display(Name = "Soyad")]
    public string Soyad { get; set; } = string.Empty;

    [Required(ErrorMessage = "Uzmanlık alanı zorunludur.")]
    [StringLength(100)]
    [Display(Name = "Uzmanlık Alanı")]
    public string UzmanlikAlani { get; set; } = string.Empty;

    [Phone(ErrorMessage = "Geçerli bir telefon numarası giriniz.")]
    [StringLength(20)]
    [Display(Name = "Telefon")]
    public string? Telefon { get; set; }

    [EmailAddress(ErrorMessage = "Geçerli bir e-posta adresi giriniz.")]
    [StringLength(100)]
    [Display(Name = "E-posta")]
    public string? Email { get; set; }

    /// <summary>Veterinerin giriş yaptığı kullanıcı hesabı (Identity, "Veteriner" rolü).</summary>
    public string? KullaniciId { get; set; }
    public Kullanici? Kullanici { get; set; }

    [Display(Name = "Aktif")]
    public bool Aktif { get; set; } = true;

    [Display(Name = "Ad Soyad")]
    public string AdSoyad => $"{Ad} {Soyad}";

    /// <summary>Veterinerin verebildiği hizmetler (çoka-çok).</summary>
    public ICollection<Hizmet> Hizmetler { get; set; } = new List<Hizmet>();

    /// <summary>Haftalık müsaitlik saatleri.</summary>
    public ICollection<CalismaSaati> CalismaSaatleri { get; set; } = new List<CalismaSaati>();

    public ICollection<Randevu> Randevular { get; set; } = new List<Randevu>();
}
