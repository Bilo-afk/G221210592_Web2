namespace VetKlinik.Dtos;

// Randevu formunun kullandığı herkese açık REST API uçlarının veri transfer nesneleri.
// (Entity sınıfları doğrudan dışarı açılmaz; sadece gereken alanlar döndürülür.)

public record HizmetDto(int Id, string Ad, string? Aciklama, int SureDakika, decimal Ucret);

public record CalismaSaatiDto(string Gun, string Baslangic, string Bitis);

public record VeterinerDto(
    int Id,
    string AdSoyad,
    string UzmanlikAlani,
    IEnumerable<string> Hizmetler,
    IEnumerable<CalismaSaatiDto> CalismaSaatleri);

public record MusaitSaatlerDto(int VeterinerId, int HizmetId, string Tarih, int SureDakika, IEnumerable<string> Saatler);

/// <summary>POST /api/randevular gövdesi. Doğrulama hatalarında API 400 (ValidationProblem) döner.</summary>
public class RandevuOlusturDto
{
    [System.ComponentModel.DataAnnotations.Range(1, int.MaxValue, ErrorMessage = "hayvanId zorunludur.")]
    public int HayvanId { get; set; }

    [System.ComponentModel.DataAnnotations.Range(1, int.MaxValue, ErrorMessage = "veterinerId zorunludur.")]
    public int VeterinerId { get; set; }

    [System.ComponentModel.DataAnnotations.Range(1, int.MaxValue, ErrorMessage = "hizmetId zorunludur.")]
    public int HizmetId { get; set; }

    /// <summary>Başlangıç zamanı, ör. "2026-12-21T10:00".</summary>
    [System.ComponentModel.DataAnnotations.Required(ErrorMessage = "baslangic zorunludur (ör. 2026-12-21T10:00).")]
    public DateTime? Baslangic { get; set; }

    [System.ComponentModel.DataAnnotations.StringLength(500, ErrorMessage = "notlar en fazla 500 karakter olabilir.")]
    public string? Notlar { get; set; }
}
