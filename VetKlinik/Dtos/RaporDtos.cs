namespace VetKlinik.Dtos;

// Raporlama REST API'sinin (LINQ sorguları) döndürdüğü veri transfer nesneleri.

public record RandevuDto(
    int Id,
    string Hayvan,
    string Tur,
    string Sahip,
    string Veteriner,
    string Hizmet,
    DateTime Baslangic,
    DateTime Bitis,
    decimal Ucret,
    string Durum);

public record GenelOzetDto(
    int HizmetSayisi,
    int VeterinerSayisi,
    int UyeSayisi,
    int HayvanSayisi,
    int ToplamRandevu,
    int BekleyenRandevu,
    int BugunkuRandevu,
    decimal TamamlananCiro,
    IEnumerable<DurumSayisiDto> DurumDagilimi);

public record DurumSayisiDto(string Durum, int Sayi);

public record VeterinerPerformansDto(
    int VeterinerId,
    string Veteriner,
    string UzmanlikAlani,
    int ToplamRandevu,
    int Tamamlanan,
    int Bekleyen,
    int Reddedilen,
    decimal Ciro);

public record HizmetIstatistikDto(int HizmetId, string Hizmet, int RandevuSayisi, int Tamamlanan, decimal Ciro, double OrtalamaGunlukTalep);

public record AylikRandevuDto(int Yil, int Ay, string Donem, int RandevuSayisi, decimal Ciro);

public record TurDagilimiDto(string Tur, int HayvanSayisi);

public record YaklasanAsiDto(int AsiKaydiId, string Hayvan, string Sahip, string AsiAdi, DateOnly SonUygulama, DateOnly SonrakiDoz, int KalanGun);
