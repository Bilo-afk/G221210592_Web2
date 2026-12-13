using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;
using VetKlinik.Models;

namespace VetKlinik.Data;

public class AppDbContext : IdentityDbContext<Kullanici>
{
    public AppDbContext(DbContextOptions<AppDbContext> options) : base(options) { }

    public DbSet<Hizmet> Hizmetler => Set<Hizmet>();
    public DbSet<Veteriner> Veterinerler => Set<Veteriner>();
    public DbSet<CalismaSaati> CalismaSaatleri => Set<CalismaSaati>();
    public DbSet<Hayvan> Hayvanlar => Set<Hayvan>();
    public DbSet<AsiKaydi> AsiKayitlari => Set<AsiKaydi>();
    public DbSet<Randevu> Randevular => Set<Randevu>();

    protected override void ConfigureConventions(ModelConfigurationBuilder configurationBuilder)
    {
        // SQLite decimal'i TEXT olarak saklar; bu durumda sıralama/toplama (SUM, ORDER BY)
        // veritabanında yapılamaz. double olarak saklayınca LINQ raporları SQL'e çevrilebilir.
        configurationBuilder.Properties<decimal>().HaveConversion<double>();
    }

    protected override void OnModelCreating(ModelBuilder builder)
    {
        base.OnModelCreating(builder);

        builder.Entity<Hizmet>(e =>
        {
            e.HasIndex(h => h.Ad).IsUnique();
        });

        builder.Entity<Veteriner>(e =>
        {
            e.Ignore(v => v.AdSoyad);

            // Veteriner <-> Hizmet çoka-çok (VeterinerHizmet ara tablosu)
            e.HasMany(v => v.Hizmetler)
             .WithMany(h => h.Veterinerler)
             .UsingEntity(j => j.ToTable("VeterinerHizmetleri"));

            // Bir kullanıcı hesabı en fazla bir veterinere bağlanabilir.
            e.HasOne(v => v.Kullanici)
             .WithMany()
             .HasForeignKey(v => v.KullaniciId)
             .OnDelete(DeleteBehavior.SetNull);
            e.HasIndex(v => v.KullaniciId).IsUnique();
        });

        builder.Entity<CalismaSaati>(e =>
        {
            e.HasOne(c => c.Veteriner)
             .WithMany(v => v.CalismaSaatleri)
             .HasForeignKey(c => c.VeterinerId)
             .OnDelete(DeleteBehavior.Cascade);
            e.HasIndex(c => new { c.VeterinerId, c.Gun });
        });

        builder.Entity<Kullanici>(e =>
        {
            e.Ignore(k => k.AdSoyad);
            // MCP isteğinde anahtar özetiyle kullanıcı bulunur; her anahtar tek bir kullanıcıya aittir.
            e.HasIndex(k => k.McpAnahtarHash).IsUnique();
        });

        builder.Entity<Hayvan>(e =>
        {
            e.Ignore(h => h.Yas);
            e.HasOne(h => h.Sahip)
             .WithMany(k => k.Hayvanlar)
             .HasForeignKey(h => h.SahipId)
             .OnDelete(DeleteBehavior.Cascade);
        });

        builder.Entity<AsiKaydi>(e =>
        {
            e.HasOne(a => a.Hayvan)
             .WithMany(h => h.AsiKayitlari)
             .HasForeignKey(a => a.HayvanId)
             .OnDelete(DeleteBehavior.Cascade);
            e.HasOne(a => a.Veteriner)
             .WithMany()
             .HasForeignKey(a => a.VeterinerId)
             .OnDelete(DeleteBehavior.SetNull);
        });

        builder.Entity<Randevu>(e =>
        {
            e.HasOne(r => r.Hayvan)
             .WithMany(h => h.Randevular)
             .HasForeignKey(r => r.HayvanId)
             .OnDelete(DeleteBehavior.Cascade);

            // Randevusu olan veteriner/hizmet silinemez (geçmiş kayıtlar korunur).
            e.HasOne(r => r.Veteriner)
             .WithMany(v => v.Randevular)
             .HasForeignKey(r => r.VeterinerId)
             .OnDelete(DeleteBehavior.Restrict);
            e.HasOne(r => r.Hizmet)
             .WithMany(h => h.Randevular)
             .HasForeignKey(r => r.HizmetId)
             .OnDelete(DeleteBehavior.Restrict);

            // Çakışma kontrolü sorguları için
            e.HasIndex(r => new { r.VeterinerId, r.BaslangicZamani });
            e.HasIndex(r => r.Durum);
        });
    }
}
