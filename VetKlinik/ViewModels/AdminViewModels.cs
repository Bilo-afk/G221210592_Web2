using VetKlinik.Models;

namespace VetKlinik.ViewModels;

/// <summary>Bir günün randevu sayısı (yönetim panelindeki haftalık doluluk grafiği).</summary>
public record GunlukSayi(DateTime Gun, int Sayi);

/// <summary>Yönetim paneli ana sayfasının verileri.</summary>
public class AdminPanelViewModel
{
    public List<Randevu> BugunkuRandevular { get; set; } = new();
    public List<Randevu> Bekleyenler { get; set; } = new();
    public int BekleyenSayisi { get; set; }
    public int TamamlanacakSayisi { get; set; }
    public int UyeSayisi { get; set; }
    public int HayvanSayisi { get; set; }
    public int AktifVeterinerSayisi { get; set; }
    public int AktifHizmetSayisi { get; set; }
    public decimal AyCirosu { get; set; }
    public List<GunlukSayi> Haftalik { get; set; } = new();
    public List<Veteriner> Veterinerler { get; set; } = new();
}

/// <summary>Kullanıcılar listesindeki bir satır: hesap + rolü.</summary>
public record KullaniciSatiri(Kullanici Kullanici, string Rol);
