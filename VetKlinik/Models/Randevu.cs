using System.ComponentModel.DataAnnotations;

namespace VetKlinik.Models;

/// <summary>
/// Bir hayvan için, bir veterinerden, belirli bir hizmete alınan randevu.
/// "Bekliyor" durumunda oluşturulur; admin/veteriner onaylar veya reddeder.
/// </summary>
public class Randevu
{
    public int Id { get; set; }

    [Display(Name = "Hayvan")]
    public int HayvanId { get; set; }
    public Hayvan? Hayvan { get; set; }

    [Display(Name = "Veteriner")]
    public int VeterinerId { get; set; }
    public Veteriner? Veteriner { get; set; }

    [Display(Name = "Hizmet")]
    public int HizmetId { get; set; }
    public Hizmet? Hizmet { get; set; }

    [DataType(DataType.DateTime)]
    [Display(Name = "Başlangıç")]
    public DateTime BaslangicZamani { get; set; }

    /// <summary>
    /// Başlangıç + hizmet süresi. Çakışma kontrolünü veritabanında sorgulayabilmek
    /// için hesaplanıp saklanır (randevu oluşturulurken atanır).
    /// </summary>
    [DataType(DataType.DateTime)]
    [Display(Name = "Bitiş")]
    public DateTime BitisZamani { get; set; }

    /// <summary>Randevu anındaki hizmet ücreti (hizmet ücreti sonradan değişse de korunur).</summary>
    [DataType(DataType.Currency)]
    [Display(Name = "Ücret (₺)")]
    public decimal Ucret { get; set; }

    [Display(Name = "Durum")]
    public RandevuDurumu Durum { get; set; } = RandevuDurumu.Bekliyor;

    [StringLength(500)]
    [Display(Name = "Notlar")]
    public string? Notlar { get; set; }

    /// <summary>Randevu tamamlandıktan sonra veteriner hekimin girdiği muayene notu (bulgular, tedavi, öneriler).</summary>
    [StringLength(2000, ErrorMessage = "Muayene notu en fazla {1} karakter olabilir.")]
    [Display(Name = "Muayene Notu")]
    public string? MuayeneNotu { get; set; }

    [Display(Name = "Muayene Notu Tarihi")]
    public DateTime? MuayeneNotuTarihi { get; set; }

    [Display(Name = "Oluşturulma Zamanı")]
    public DateTime OlusturmaZamani { get; set; } = DateTime.Now;

    /// <summary>İki zaman aralığı çakışıyor mu? (Bitiş anı = diğerinin başlangıcı ise çakışma sayılmaz.)</summary>
    public bool CakisiyorMu(DateTime baslangic, DateTime bitis) =>
        BaslangicZamani < bitis && baslangic < BitisZamani;
}
