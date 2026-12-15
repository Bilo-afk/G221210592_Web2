using Microsoft.EntityFrameworkCore;
using VetKlinik.Data;
using VetKlinik.Models;

namespace VetKlinik.Services;

public sealed record IslemSonucu(bool Basarili, string Mesaj, Randevu? Randevu = null)
{
    public static IslemSonucu Hata(string mesaj) => new(false, mesaj);
}

/// <summary>
/// Randevu iş kuralları: müsait saatlerin hesaplanması, çakışma kontrolü, oluşturma ve durum geçişleri.
/// MVC controller'ları, REST API ve MCP araçları aynı kuralları buradan kullanır.
/// </summary>
public class RandevuServisi
{
    /// <summary>Randevu saatleri bu aralıklarla önerilir.</summary>
    public const int SlotAraligiDakika = 15;

    /// <summary>Saat dilimini meşgul eden durumlar (reddedilen/iptal edilen randevular saati boşaltır).</summary>
    public static readonly RandevuDurumu[] AktifDurumlar = { RandevuDurumu.Bekliyor, RandevuDurumu.Onaylandi };

    private readonly AppDbContext _db;

    public RandevuServisi(AppDbContext db) => _db = db;

    /// <summary>
    /// Veterinerin o gün, verilen hizmet için başlayabileceği boş saatler.
    /// haricRandevuId: randevu düzenlenirken randevunun kendi saati dolu sayılmaz.
    /// </summary>
    public async Task<List<TimeOnly>> MusaitSaatlerAsync(int veterinerId, int hizmetId, DateOnly tarih, int? haricRandevuId = null)
    {
        var hizmet = await _db.Hizmetler.AsNoTracking().FirstOrDefaultAsync(h => h.Id == hizmetId && h.Aktif);
        if (hizmet is null) return new();

        var vetHizmetiVeriyor = await _db.Veterinerler
            .AnyAsync(v => v.Id == veterinerId && v.Aktif && v.Hizmetler.Any(h => h.Id == hizmetId));
        if (!vetHizmetiVeriyor) return new();

        var mesaiAraliklari = await _db.CalismaSaatleri.AsNoTracking()
            .Where(c => c.VeterinerId == veterinerId && c.Gun == tarih.DayOfWeek)
            .OrderBy(c => c.BaslangicSaati)
            .ToListAsync();

        var gunBasi = tarih.ToDateTime(TimeOnly.MinValue);
        var gunSonu = gunBasi.AddDays(1);
        var doluAraliklar = await _db.Randevular.AsNoTracking()
            .Where(r => r.VeterinerId == veterinerId
                        && r.Id != haricRandevuId
                        && AktifDurumlar.Contains(r.Durum)
                        && r.BaslangicZamani < gunSonu && r.BitisZamani > gunBasi)
            .Select(r => new { r.BaslangicZamani, r.BitisZamani })
            .ToListAsync();

        var simdi = DateTime.Now;
        var sonuc = new List<TimeOnly>();
        foreach (var mesai in mesaiAraliklari)
        {
            var bitisSiniri = tarih.ToDateTime(mesai.BitisSaati);
            for (var bas = tarih.ToDateTime(mesai.BaslangicSaati); bas.AddMinutes(hizmet.SureDakika) <= bitisSiniri; bas = bas.AddMinutes(SlotAraligiDakika))
            {
                var bit = bas.AddMinutes(hizmet.SureDakika);
                if (bas <= simdi) continue;
                if (doluAraliklar.Any(d => d.BaslangicZamani < bit && bas < d.BitisZamani)) continue;
                sonuc.Add(TimeOnly.FromDateTime(bas));
            }
        }
        return sonuc;
    }

    /// <summary>
    /// Tüm kuralları kontrol ederek "Bekliyor" durumunda randevu oluşturur.
    /// Hayvanın giriş yapan kullanıcıya ait olup olmadığı çağıran tarafta kontrol edilmelidir.
    /// </summary>
    public async Task<IslemSonucu> OlusturAsync(int hayvanId, int veterinerId, int hizmetId, DateTime baslangic, string? notlar)
    {
        var kontrol = await KurallariKontrolEtAsync(hayvanId, veterinerId, hizmetId, baslangic, haricRandevuId: null);
        if (kontrol.Hata is not null) return IslemSonucu.Hata(kontrol.Hata);

        var randevu = new Randevu
        {
            HayvanId = hayvanId,
            VeterinerId = veterinerId,
            HizmetId = hizmetId,
            BaslangicZamani = kontrol.Baslangic,
            BitisZamani = kontrol.Bitis,
            Ucret = kontrol.Hizmet!.Ucret,
            Durum = RandevuDurumu.Bekliyor,
            Notlar = string.IsNullOrWhiteSpace(notlar) ? null : notlar.Trim(),
            OlusturmaZamani = DateTime.Now
        };
        _db.Randevular.Add(randevu);
        await _db.SaveChangesAsync();
        return new IslemSonucu(true, "Randevu talebiniz alındı. Onaylandığında durumu 'Onaylandı' olarak güncellenecektir.", randevu);
    }

    /// <summary>
    /// Bekleyen/onaylı ve henüz başlamamış bir randevuyu günceller (veteriner, hizmet, zaman, not).
    /// Oluşturmadaki tüm kurallar randevunun kendisi hariç tutularak yeniden uygulanır.
    /// Zaman, veteriner veya hizmet değişirse randevu yeniden onaya düşer (Bekliyor) ve ücret yeni hizmete göre güncellenir.
    /// Yetki (kimin düzenleyebileceği) çağıran tarafta kontrol edilmelidir.
    /// </summary>
    public async Task<IslemSonucu> GuncelleAsync(int randevuId, int veterinerId, int hizmetId, DateTime baslangic, string? notlar)
    {
        var randevu = await _db.Randevular.FirstOrDefaultAsync(r => r.Id == randevuId);
        if (randevu is null) return IslemSonucu.Hata("Randevu bulunamadı.");
        if (!DuzenlenebilirMi(randevu))
            return IslemSonucu.Hata("Yalnızca başlamamış, bekleyen veya onaylı randevular düzenlenebilir.");

        var kontrol = await KurallariKontrolEtAsync(randevu.HayvanId, veterinerId, hizmetId, baslangic, randevu.Id);
        if (kontrol.Hata is not null) return IslemSonucu.Hata(kontrol.Hata);

        var planDegisti = randevu.VeterinerId != veterinerId || randevu.HizmetId != hizmetId
                          || randevu.BaslangicZamani != kontrol.Baslangic;

        randevu.VeterinerId = veterinerId;
        randevu.HizmetId = hizmetId;
        randevu.BaslangicZamani = kontrol.Baslangic;
        randevu.BitisZamani = kontrol.Bitis;
        randevu.Ucret = kontrol.Hizmet!.Ucret;
        randevu.Notlar = string.IsNullOrWhiteSpace(notlar) ? null : notlar.Trim();
        if (planDegisti) randevu.Durum = RandevuDurumu.Bekliyor;
        await _db.SaveChangesAsync();

        return new IslemSonucu(true, planDegisti
            ? "Randevu güncellendi. Zaman, veteriner veya hizmet değiştiği için randevu yeniden onay bekliyor."
            : "Randevu notu güncellendi.", randevu);
    }

    /// <summary>Randevu düzenlenebilir mi: bekleyen/onaylı ve başlangıcı gelecekte.</summary>
    public static bool DuzenlenebilirMi(Randevu r) => AktifDurumlar.Contains(r.Durum) && r.BaslangicZamani > DateTime.Now;

    private sealed record KuralKontrolu(string? Hata, Hizmet? Hizmet = null, DateTime Baslangic = default, DateTime Bitis = default);

    /// <summary>
    /// Oluşturma ve güncellemede ortak iş kuralları: hizmet/veteriner aktif mi, veteriner hizmeti veriyor mu,
    /// geçmiş/3 aydan ileri tarih, mesai içinde mi, veteriner ve hayvan için çakışma var mı.
    /// haricRandevuId verilirse o randevu çakışma kontrolünde yok sayılır (düzenleme).
    /// </summary>
    private async Task<KuralKontrolu> KurallariKontrolEtAsync(int hayvanId, int veterinerId, int hizmetId, DateTime baslangic, int? haricRandevuId)
    {
        var hayvan = await _db.Hayvanlar.FindAsync(hayvanId);
        if (hayvan is null) return new("Hayvan bulunamadı.");

        var hizmet = await _db.Hizmetler.FirstOrDefaultAsync(h => h.Id == hizmetId);
        if (hizmet is null || !hizmet.Aktif) return new("Seçilen hizmet bulunamadı veya şu anda verilmiyor.");

        var vet = await _db.Veterinerler.Include(v => v.Hizmetler).FirstOrDefaultAsync(v => v.Id == veterinerId);
        if (vet is null || !vet.Aktif) return new("Seçilen veteriner bulunamadı veya aktif değil.");
        if (vet.Hizmetler.All(h => h.Id != hizmetId))
            return new($"{vet.AdSoyad} '{hizmet.Ad}' hizmetini vermemektedir.");

        baslangic = new DateTime(baslangic.Year, baslangic.Month, baslangic.Day, baslangic.Hour, baslangic.Minute, 0);
        if (baslangic <= DateTime.Now) return new("Geçmiş bir zamana randevu alınamaz.");
        if (baslangic > DateTime.Now.AddMonths(3)) return new("En fazla 3 ay sonrasına randevu alınabilir.");

        var bitis = baslangic.AddMinutes(hizmet.SureDakika);
        var basSaat = TimeOnly.FromDateTime(baslangic);
        var bitSaat = TimeOnly.FromDateTime(bitis);
        var mesaideMi = bitis.Date == baslangic.Date && await _db.CalismaSaatleri.AnyAsync(c =>
            c.VeterinerId == veterinerId && c.Gun == baslangic.DayOfWeek &&
            c.BaslangicSaati <= basSaat && c.BitisSaati >= bitSaat);
        if (!mesaideMi)
            return new($"{vet.AdSoyad} seçilen gün ve saatte ({baslangic:dd.MM.yyyy HH:mm}-{bitis:HH:mm}) çalışmıyor.");

        var vetCakisma = await CakisanRandevuAsync(r => r.VeterinerId == veterinerId && r.Id != haricRandevuId, baslangic, bitis);
        if (vetCakisma is not null)
            return new($"{vet.AdSoyad} bu saatte dolu ({vetCakisma.BaslangicZamani:HH:mm}-{vetCakisma.BitisZamani:HH:mm} arası başka bir randevusu var).");

        var hayvanCakisma = await CakisanRandevuAsync(r => r.HayvanId == hayvanId && r.Id != haricRandevuId, baslangic, bitis);
        if (hayvanCakisma is not null)
            return new($"{hayvan.Ad} için bu saatlerle çakışan başka bir randevu var ({hayvanCakisma.BaslangicZamani:dd.MM.yyyy HH:mm}).");

        return new(null, hizmet, baslangic, bitis);
    }

    /// <summary>İzin verilen durum geçişlerini uygular.</summary>
    public async Task<IslemSonucu> DurumDegistirAsync(int randevuId, RandevuDurumu yeniDurum)
    {
        var randevu = await _db.Randevular.Include(r => r.Hayvan).FirstOrDefaultAsync(r => r.Id == randevuId);
        if (randevu is null) return IslemSonucu.Hata("Randevu bulunamadı.");

        if (!GecisGecerliMi(randevu.Durum, yeniDurum))
            return IslemSonucu.Hata($"'{randevu.Durum.Goster()}' durumundaki randevu '{yeniDurum.Goster()}' yapılamaz.");

        if (yeniDurum == RandevuDurumu.Onaylandi)
        {
            if (randevu.BaslangicZamani <= DateTime.Now)
                return IslemSonucu.Hata("Başlangıç zamanı geçmiş bir randevu onaylanamaz.");
            var cakisma = await CakisanRandevuAsync(
                r => r.VeterinerId == randevu.VeterinerId && r.Id != randevu.Id && r.Durum == RandevuDurumu.Onaylandi,
                randevu.BaslangicZamani, randevu.BitisZamani);
            if (cakisma is not null)
                return IslemSonucu.Hata("Veterinerin bu saatte onaylanmış başka bir randevusu var.");
        }

        if (yeniDurum == RandevuDurumu.Tamamlandi && randevu.BaslangicZamani > DateTime.Now)
            return IslemSonucu.Hata("Henüz başlamamış bir randevu tamamlandı olarak işaretlenemez.");

        randevu.Durum = yeniDurum;
        await _db.SaveChangesAsync();
        return new IslemSonucu(true, $"Randevu durumu '{yeniDurum.Goster()}' olarak güncellendi.", randevu);
    }

    public static bool GecisGecerliMi(RandevuDurumu mevcut, RandevuDurumu yeni) => (mevcut, yeni) switch
    {
        (RandevuDurumu.Bekliyor, RandevuDurumu.Onaylandi) => true,
        (RandevuDurumu.Bekliyor, RandevuDurumu.Reddedildi) => true,
        (RandevuDurumu.Bekliyor, RandevuDurumu.IptalEdildi) => true,
        (RandevuDurumu.Onaylandi, RandevuDurumu.IptalEdildi) => true,
        (RandevuDurumu.Onaylandi, RandevuDurumu.Tamamlandi) => true,
        _ => false
    };

    private Task<Randevu?> CakisanRandevuAsync(
        System.Linq.Expressions.Expression<Func<Randevu, bool>> filtre, DateTime baslangic, DateTime bitis) =>
        _db.Randevular.AsNoTracking()
            .Where(filtre)
            .Where(r => AktifDurumlar.Contains(r.Durum) && r.BaslangicZamani < bitis && baslangic < r.BitisZamani)
            .FirstOrDefaultAsync();
}
