using System.ComponentModel.DataAnnotations;

namespace VetKlinik.Models;

/// <summary>Klinik hizmeti (muayene, aşı, kısırlaştırma, diş temizliği vb.).</summary>
public class Hizmet
{
    public int Id { get; set; }

    [Required(ErrorMessage = "Hizmet adı zorunludur.")]
    [StringLength(100, ErrorMessage = "Hizmet adı en fazla {1} karakter olabilir.")]
    [Display(Name = "Hizmet Adı")]
    public string Ad { get; set; } = string.Empty;

    [StringLength(500)]
    [Display(Name = "Açıklama")]
    public string? Aciklama { get; set; }

    [Range(5, 480, ErrorMessage = "Süre {1} ile {2} dakika arasında olmalıdır.")]
    [Display(Name = "Süre (dk)")]
    public int SureDakika { get; set; }

    [Range(typeof(decimal), "0", "100000", ErrorMessage = "Ücret {1} ile {2} arasında olmalıdır.")]
    [DataType(DataType.Currency)]
    [Display(Name = "Ücret (₺)")]
    public decimal Ucret { get; set; }

    [Display(Name = "Aktif")]
    public bool Aktif { get; set; } = true;

    /// <summary>Bu hizmeti verebilen veterinerler (çoka-çok).</summary>
    public ICollection<Veteriner> Veterinerler { get; set; } = new List<Veteriner>();

    public ICollection<Randevu> Randevular { get; set; } = new List<Randevu>();
}
