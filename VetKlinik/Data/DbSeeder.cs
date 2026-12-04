using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using VetKlinik.Models;

namespace VetKlinik.Data;

/// <summary>
/// Uygulama ilk çalıştığında veritabanını oluşturur (migration) ve örnek verileri ekler.
/// </summary>
public static class DbSeeder
{
    public const string AdminEmail = "g221210592@sakarya.edu.tr";
    public const string AdminSifre = "sau";

    public static async Task SeedAsync(IServiceProvider services)
    {
        using var scope = services.CreateScope();
        var sp = scope.ServiceProvider;
        var db = sp.GetRequiredService<AppDbContext>();
        var userManager = sp.GetRequiredService<UserManager<Kullanici>>();
        var roleManager = sp.GetRequiredService<RoleManager<IdentityRole>>();

        await db.Database.MigrateAsync();

        foreach (var rol in new[] { Roller.Admin, Roller.Veteriner, Roller.Uye })
        {
            if (!await roleManager.RoleExistsAsync(rol))
                await roleManager.CreateAsync(new IdentityRole(rol));
        }

        await KullaniciOlusturAsync(userManager, AdminEmail, AdminSifre, "Belal", "Alhamid", Roller.Admin);

        if (await db.Hizmetler.AnyAsync())
            return; // örnek veriler daha önce eklenmiş

        // ---- Hizmetler ----
        var muayene = new Hizmet { Ad = "Genel Muayene", Aciklama = "Genel sağlık kontrolü ve fiziksel muayene.", SureDakika = 30, Ucret = 500 };
        var asi = new Hizmet { Ad = "Aşı Uygulaması", Aciklama = "Karma, kuduz, iç-dış parazit vb. aşı uygulamaları.", SureDakika = 15, Ucret = 350 };
        var kisir = new Hizmet { Ad = "Kısırlaştırma", Aciklama = "Kedi ve köpekler için kısırlaştırma operasyonu.", SureDakika = 120, Ucret = 4000 };
        var dis = new Hizmet { Ad = "Diş Temizliği", Aciklama = "Ultrasonik diş taşı temizliği.", SureDakika = 60, Ucret = 1500 };
        var tahlil = new Hizmet { Ad = "Kan Tahlili", Aciklama = "Hemogram ve biyokimya paneli.", SureDakika = 20, Ucret = 800 };
        var tirnak = new Hizmet { Ad = "Tırnak Kesimi", Aciklama = "Tırnak kesimi ve pati bakımı.", SureDakika = 15, Ucret = 150 };
        db.Hizmetler.AddRange(muayene, asi, kisir, dis, tahlil, tirnak);

        // ---- Veterinerler (+ giriş hesapları) ----
        var vet1Hesap = await KullaniciOlusturAsync(userManager, "ayse.yilmaz@vetklinik.com", "vet123", "Ayşe", "Yılmaz", Roller.Veteriner);
        var vet2Hesap = await KullaniciOlusturAsync(userManager, "mehmet.demir@vetklinik.com", "vet123", "Mehmet", "Demir", Roller.Veteriner);
        var vet3Hesap = await KullaniciOlusturAsync(userManager, "zeynep.kaya@vetklinik.com", "vet123", "Zeynep", "Kaya", Roller.Veteriner);

        var vet1 = new Veteriner
        {
            Ad = "Ayşe", Soyad = "Yılmaz", UzmanlikAlani = "İç Hastalıkları", Telefon = "0264 555 10 01",
            Email = vet1Hesap.Email, KullaniciId = vet1Hesap.Id,
            Hizmetler = { muayene, asi, tahlil, tirnak }
        };
        var vet2 = new Veteriner
        {
            Ad = "Mehmet", Soyad = "Demir", UzmanlikAlani = "Cerrahi", Telefon = "0264 555 10 02",
            Email = vet2Hesap.Email, KullaniciId = vet2Hesap.Id,
            Hizmetler = { muayene, kisir, dis }
        };
        var vet3 = new Veteriner
        {
            Ad = "Zeynep", Soyad = "Kaya", UzmanlikAlani = "Koruyucu Hekimlik ve Aşılama", Telefon = "0264 555 10 03",
            Email = vet3Hesap.Email, KullaniciId = vet3Hesap.Id,
            Hizmetler = { muayene, asi, tirnak, tahlil }
        };
        db.Veterinerler.AddRange(vet1, vet2, vet3);

        // Hafta içi 09:00-17:00; vet1 ve vet3 cumartesi 09:00-13:00
        foreach (var vet in new[] { vet1, vet2, vet3 })
        {
            for (var gun = DayOfWeek.Monday; gun <= DayOfWeek.Friday; gun++)
                vet.CalismaSaatleri.Add(new CalismaSaati { Gun = gun, BaslangicSaati = new TimeOnly(9, 0), BitisSaati = new TimeOnly(17, 0) });
        }
        vet1.CalismaSaatleri.Add(new CalismaSaati { Gun = DayOfWeek.Saturday, BaslangicSaati = new TimeOnly(9, 0), BitisSaati = new TimeOnly(13, 0) });
        vet3.CalismaSaatleri.Add(new CalismaSaati { Gun = DayOfWeek.Saturday, BaslangicSaati = new TimeOnly(9, 0), BitisSaati = new TimeOnly(13, 0) });

        // ---- Örnek üye, hayvanlar, aşılar, randevular ----
        var uye = await KullaniciOlusturAsync(userManager, "uye@vetklinik.com", "uye123", "Ali", "Çelik", Roller.Uye);
        var bugun = DateOnly.FromDateTime(DateTime.Today);

        var pamuk = new Hayvan
        {
            Ad = "Pamuk", Tur = "Kedi", Irk = "Van Kedisi", Cinsiyet = Cinsiyet.Disi,
            DogumTarihi = bugun.AddYears(-2).AddMonths(-3), Kilo = 3.8, SahipId = uye.Id
        };
        var karabas = new Hayvan
        {
            Ad = "Karabaş", Tur = "Köpek", Irk = "Kangal", Cinsiyet = Cinsiyet.Erkek,
            DogumTarihi = bugun.AddYears(-4), Kilo = 48, SahipId = uye.Id
        };
        db.Hayvanlar.AddRange(pamuk, karabas);

        db.AsiKayitlari.AddRange(
            new AsiKaydi { Hayvan = pamuk, AsiAdi = "Karma Aşı (FVRCP)", UygulamaTarihi = bugun.AddMonths(-11), SonrakiDozTarihi = bugun.AddDays(20), Veteriner = vet3 },
            new AsiKaydi { Hayvan = pamuk, AsiAdi = "Kuduz", UygulamaTarihi = bugun.AddMonths(-6), SonrakiDozTarihi = bugun.AddMonths(6), Veteriner = vet3 },
            new AsiKaydi { Hayvan = karabas, AsiAdi = "Karma Aşı (DHPPi+L)", UygulamaTarihi = bugun.AddMonths(-12).AddDays(5), SonrakiDozTarihi = bugun.AddDays(5), Veteriner = vet1 },
            new AsiKaydi { Hayvan = karabas, AsiAdi = "Kuduz", UygulamaTarihi = bugun.AddMonths(-3), SonrakiDozTarihi = bugun.AddMonths(9), Veteriner = vet1 });

        db.Randevular.AddRange(
            RandevuYap(pamuk, vet3, asi, IsGunu(bugun.AddDays(-30)).ToDateTime(new TimeOnly(10, 0)), RandevuDurumu.Tamamlandi),
            RandevuYap(karabas, vet1, muayene, IsGunu(bugun.AddDays(-14)).ToDateTime(new TimeOnly(14, 0)), RandevuDurumu.Tamamlandi),
            RandevuYap(karabas, vet2, dis, IsGunu(bugun.AddDays(-7)).ToDateTime(new TimeOnly(11, 0)), RandevuDurumu.IptalEdildi),
            RandevuYap(pamuk, vet1, muayene, IsGunu(bugun.AddDays(2)).ToDateTime(new TimeOnly(10, 30)), RandevuDurumu.Onaylandi),
            RandevuYap(karabas, vet3, asi, IsGunu(bugun.AddDays(5)).ToDateTime(new TimeOnly(15, 0)), RandevuDurumu.Bekliyor));

        await db.SaveChangesAsync();
    }

    private static Randevu RandevuYap(Hayvan hayvan, Veteriner vet, Hizmet hizmet, DateTime baslangic, RandevuDurumu durum) => new()
    {
        Hayvan = hayvan,
        Veteriner = vet,
        Hizmet = hizmet,
        BaslangicZamani = baslangic,
        BitisZamani = baslangic.AddMinutes(hizmet.SureDakika),
        Ucret = hizmet.Ucret,
        Durum = durum,
        OlusturmaZamani = baslangic.AddDays(-3)
    };

    /// <summary>Hafta sonuna denk gelirse sonraki pazartesiye kaydırır.</summary>
    private static DateOnly IsGunu(DateOnly tarih) => tarih.DayOfWeek switch
    {
        DayOfWeek.Saturday => tarih.AddDays(2),
        DayOfWeek.Sunday => tarih.AddDays(1),
        _ => tarih
    };

    private static async Task<Kullanici> KullaniciOlusturAsync(
        UserManager<Kullanici> userManager, string email, string sifre, string ad, string soyad, string rol)
    {
        var kullanici = await userManager.FindByEmailAsync(email);
        if (kullanici is null)
        {
            kullanici = new Kullanici { UserName = email, Email = email, EmailConfirmed = true, Ad = ad, Soyad = soyad };
            var sonuc = await userManager.CreateAsync(kullanici, sifre);
            if (!sonuc.Succeeded)
                throw new InvalidOperationException(
                    $"'{email}' oluşturulamadı: {string.Join(", ", sonuc.Errors.Select(e => e.Description))}");
        }
        if (!await userManager.IsInRoleAsync(kullanici, rol))
            await userManager.AddToRoleAsync(kullanici, rol);
        return kullanici;
    }
}
