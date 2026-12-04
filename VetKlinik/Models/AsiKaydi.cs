using System.ComponentModel.DataAnnotations;

namespace VetKlinik.Models;

/// <summary>Bir hayvana uygulanan aşının kaydı (aşı geçmişi).</summary>
public class AsiKaydi : IValidatableObject
{
    public int Id { get; set; }

    [Display(Name = "Hayvan")]
    public int HayvanId { get; set; }
    public Hayvan? Hayvan { get; set; }

    [Required(ErrorMessage = "Aşı adı zorunludur.")]
    [StringLength(100)]
    [Display(Name = "Aşı Adı")]
    public string AsiAdi { get; set; } = string.Empty;

    [DataType(DataType.Date)]
    [Display(Name = "Uygulama Tarihi")]
    public DateOnly UygulamaTarihi { get; set; }

    [DataType(DataType.Date)]
    [Display(Name = "Sonraki Doz Tarihi")]
    public DateOnly? SonrakiDozTarihi { get; set; }

    /// <summary>Aşıyı uygulayan veteriner (klinik dışında yapıldıysa boş).</summary>
    [Display(Name = "Uygulayan Veteriner")]
    public int? VeterinerId { get; set; }
    public Veteriner? Veteriner { get; set; }

    [StringLength(500)]
    [Display(Name = "Notlar")]
    public string? Notlar { get; set; }

    public IEnumerable<ValidationResult> Validate(ValidationContext validationContext)
    {
        if (SonrakiDozTarihi.HasValue && SonrakiDozTarihi.Value <= UygulamaTarihi)
        {
            yield return new ValidationResult(
                "Sonraki doz tarihi uygulama tarihinden sonra olmalıdır.",
                new[] { nameof(SonrakiDozTarihi) });
        }
    }
}
