using System.ComponentModel.DataAnnotations;
using VetKlinik.Models;

namespace VetKlinik.ViewModels;

/// <summary>Veteriner ekleme/düzenleme formu: veteriner bilgileri + verdiği hizmetler + isteğe bağlı giriş hesabı.</summary>
public class VeterinerFormViewModel
{
    public Veteriner Veteriner { get; set; } = new();

    [Display(Name = "Verdiği Hizmetler")]
    public List<int> SeciliHizmetIdler { get; set; } = new();

    /// <summary>Doluysa veteriner için (e-posta adresiyle) "Veteriner" rolünde giriş hesabı oluşturulur.</summary>
    [StringLength(100, MinimumLength = 3, ErrorMessage = "Şifre en az {2} karakter olmalıdır.")]
    [DataType(DataType.Password)]
    [Display(Name = "Giriş Hesabı Şifresi")]
    public string? HesapSifresi { get; set; }

    public bool HesabiVar { get; set; }

    public List<Hizmet> TumHizmetler { get; set; } = new();
}

public class RandevuOlusturViewModel
{
    [Range(1, int.MaxValue, ErrorMessage = "Lütfen bir hayvan seçiniz.")]
    [Display(Name = "Hayvan")]
    public int HayvanId { get; set; }

    [Range(1, int.MaxValue, ErrorMessage = "Lütfen bir hizmet seçiniz.")]
    [Display(Name = "Hizmet")]
    public int HizmetId { get; set; }

    [Range(1, int.MaxValue, ErrorMessage = "Lütfen bir veteriner seçiniz.")]
    [Display(Name = "Veteriner")]
    public int VeterinerId { get; set; }

    [Required(ErrorMessage = "Lütfen bir tarih seçiniz.")]
    [DataType(DataType.Date)]
    [Display(Name = "Tarih")]
    public DateOnly? Tarih { get; set; }

    [Required(ErrorMessage = "Lütfen uygun bir saat seçiniz.")]
    [Display(Name = "Saat")]
    public TimeOnly? Saat { get; set; }

    [StringLength(500)]
    [Display(Name = "Notlar / Şikâyet")]
    public string? Notlar { get; set; }
}
