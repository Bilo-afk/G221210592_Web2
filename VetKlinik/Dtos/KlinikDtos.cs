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
