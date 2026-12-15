using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Mvc.ModelBinding.Validation;

namespace VetKlinik.Models;

/// <summary>Bir üyeye (hayvan sahibi) ait evcil hayvan.</summary>
public class Hayvan
{
    public int Id { get; set; }

    [Required(ErrorMessage = "Hayvan adı zorunludur.")]
    [StringLength(50)]
    [Display(Name = "Adı")]
    public string Ad { get; set; } = string.Empty;

    [Required(ErrorMessage = "Tür zorunludur.")]
    [StringLength(50)]
    [Display(Name = "Tür")]
    public string Tur { get; set; } = string.Empty;

    [StringLength(50)]
    [Display(Name = "Irk")]
    public string? Irk { get; set; }

    [Display(Name = "Cinsiyet")]
    public Cinsiyet Cinsiyet { get; set; }

    [DataType(DataType.Date)]
    [Display(Name = "Doğum Tarihi")]
    public DateOnly? DogumTarihi { get; set; }

    [Range(0.01, 500, ErrorMessage = "Kilo {1} ile {2} kg arasında olmalıdır.")]
    [Display(Name = "Kilo (kg)")]
    public double? Kilo { get; set; }

    [StringLength(500)]
    [Display(Name = "Notlar")]
    public string? Notlar { get; set; }

    /// <summary>
    /// Yüklenen fotoğrafın site içi yolu (ör. /uploads/hayvanlar/....jpg). Formdan doğrudan bağlanmaz;
    /// dosya FotografServisi ile doğrulanıp kaydedildikten sonra controller tarafından atanır.
    /// Boşsa kedi/köpek için hazır fotoğraf, diğer türlerde emoji gösterilir.
    /// </summary>
    [StringLength(200)]
    [ValidateNever]
    [Display(Name = "Fotoğraf")]
    public string? FotoYolu { get; set; }

    /// <summary>Sahibinin kullanıcı Id'si (Identity, "Üye" rolü).</summary>
    [Display(Name = "Sahibi")]
    [ValidateNever] // formdan gelmez; controller giriş yapan kullanıcıdan atar
    public string SahipId { get; set; } = string.Empty;
    public Kullanici? Sahip { get; set; }

    [Display(Name = "Yaş")]
    public string Yas
    {
        get
        {
            if (DogumTarihi is null) return "-";
            var bugun = DateOnly.FromDateTime(DateTime.Today);
            var ay = (bugun.Year - DogumTarihi.Value.Year) * 12 + bugun.Month - DogumTarihi.Value.Month;
            if (bugun.Day < DogumTarihi.Value.Day) ay--;
            if (ay < 0) return "-";
            return ay >= 12 ? $"{ay / 12} yaş" : $"{ay} aylık";
        }
    }

    public ICollection<AsiKaydi> AsiKayitlari { get; set; } = new List<AsiKaydi>();

    public ICollection<Randevu> Randevular { get; set; } = new List<Randevu>();
}
