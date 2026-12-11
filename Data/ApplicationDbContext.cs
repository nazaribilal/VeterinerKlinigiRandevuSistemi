using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;
using VeterinerKlinigiRandevuSistemi.Models.Entities;
using VeterinerKlinigiRandevuSistemi.Models.Enums;
using VeterinerKlinigiRandevuSistemi.Models.Identity;

namespace VeterinerKlinigiRandevuSistemi.Data;

public class ApplicationDbContext : IdentityDbContext<ApplicationUser>
{
    public ApplicationDbContext(DbContextOptions<ApplicationDbContext> options)
        : base(options)
    {
    }

    public DbSet<Klinik> Klinikler => Set<Klinik>();
    public DbSet<Hizmet> Hizmetler => Set<Hizmet>();
    public DbSet<Veteriner> Veterinerler => Set<Veteriner>();
    public DbSet<Uzmanlik> Uzmanliklar => Set<Uzmanlik>();
    public DbSet<VeterinerUzmanlik> VeterinerUzmanliklar => Set<VeterinerUzmanlik>();
    public DbSet<VeterinerHizmet> VeterinerHizmetler => Set<VeterinerHizmet>();
    public DbSet<CalismaSaati> CalismaSaatleri => Set<CalismaSaati>();
    public DbSet<EvcilHayvanSahibi> EvcilHayvanSahipleri => Set<EvcilHayvanSahibi>();
    public DbSet<EvcilHayvan> EvcilHayvanlar => Set<EvcilHayvan>();
    public DbSet<AsiKaydi> AsiKayitlari => Set<AsiKaydi>();
    public DbSet<Randevu> Randevular => Set<Randevu>();
    public DbSet<MuayeneNotu> MuayeneNotlari => Set<MuayeneNotu>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);

        ConfigureApplicationUser(modelBuilder);
        ConfigureKlinik(modelBuilder);
        ConfigureHizmet(modelBuilder);
        ConfigureVeteriner(modelBuilder);
        ConfigureUzmanlik(modelBuilder);
        ConfigureVeterinerUzmanlik(modelBuilder);
        ConfigureVeterinerHizmet(modelBuilder);
        ConfigureCalismaSaati(modelBuilder);
        ConfigureEvcilHayvanSahibi(modelBuilder);
        ConfigureEvcilHayvan(modelBuilder);
        ConfigureAsiKaydi(modelBuilder);
        ConfigureRandevu(modelBuilder);
        ConfigureMuayeneNotu(modelBuilder);
    }

    private static void ConfigureApplicationUser(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<ApplicationUser>(entity =>
        {
            entity.Property(u => u.Ad).IsRequired().HasMaxLength(80);
            entity.Property(u => u.Soyad).IsRequired().HasMaxLength(80);
            entity.Property(u => u.OlusturulmaTarihi)
                .HasColumnType("datetime2(0)")
                .HasDefaultValueSql("SYSUTCDATETIME()");
        });
    }

    private static void ConfigureKlinik(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<Klinik>(entity =>
        {
            entity.ToTable("Klinikler", t =>
            {
                t.HasCheckConstraint("CK_Klinikler_CalismaSaatleri", "[KapanisSaati] > [AcilisSaati]");
            });

            entity.HasKey(k => k.Id);

            entity.Property(k => k.Ad).IsRequired().HasMaxLength(150);
            entity.Property(k => k.Adres).IsRequired().HasMaxLength(300);
            entity.Property(k => k.Telefon).IsRequired().HasMaxLength(20);
            entity.Property(k => k.Eposta).HasMaxLength(150);
            entity.Property(k => k.AcilisSaati).HasColumnType("time(0)");
            entity.Property(k => k.KapanisSaati).HasColumnType("time(0)");
            entity.Property(k => k.CalismaGunleri).HasMaxLength(100);
            entity.Property(k => k.Aciklama).HasMaxLength(500);
            entity.Property(k => k.OlusturulmaTarihi)
                .HasColumnType("datetime2(0)")
                .HasDefaultValueSql("SYSUTCDATETIME()");

            entity.HasIndex(k => k.Ad).IsUnique();
        });
    }

    private static void ConfigureHizmet(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<Hizmet>(entity =>
        {
            entity.ToTable("Hizmetler", t =>
            {
                t.HasCheckConstraint("CK_Hizmetler_SureDakika", "[SureDakika] >= 5 AND [SureDakika] <= 480");
                t.HasCheckConstraint("CK_Hizmetler_Ucret", "[Ucret] >= 0");
            });

            entity.HasKey(h => h.Id);

            entity.Property(h => h.Ad).IsRequired().HasMaxLength(120);
            entity.Property(h => h.Aciklama).HasMaxLength(500);
            entity.Property(h => h.Ucret).HasPrecision(10, 2);

            entity.HasIndex(h => new { h.KlinikId, h.Ad }).IsUnique();

            entity.HasOne(h => h.Klinik)
                .WithMany(k => k.Hizmetler)
                .HasForeignKey(h => h.KlinikId)
                .OnDelete(DeleteBehavior.Restrict);
        });
    }

    private static void ConfigureVeteriner(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<Veteriner>(entity =>
        {
            entity.ToTable("Veterinerler");

            entity.HasKey(v => v.Id);

            entity.Property(v => v.KullaniciId).HasMaxLength(450);
            entity.Property(v => v.Ad).IsRequired().HasMaxLength(80);
            entity.Property(v => v.Soyad).IsRequired().HasMaxLength(80);
            entity.Property(v => v.Unvan).HasMaxLength(60);
            entity.Property(v => v.Telefon).IsRequired().HasMaxLength(20);
            entity.Property(v => v.Eposta).IsRequired().HasMaxLength(150);
            entity.Property(v => v.LisansNo).HasMaxLength(50);
            entity.Property(v => v.OlusturulmaTarihi)
                .HasColumnType("datetime2(0)")
                .HasDefaultValueSql("SYSUTCDATETIME()");

            entity.HasIndex(v => v.Eposta).IsUnique();
            entity.HasIndex(v => v.LisansNo)
                .IsUnique()
                .HasFilter("[LisansNo] IS NOT NULL");
            entity.HasIndex(v => v.KullaniciId)
                .IsUnique()
                .HasFilter("[KullaniciId] IS NOT NULL");

            entity.HasOne(v => v.Klinik)
                .WithMany(k => k.Veterinerler)
                .HasForeignKey(v => v.KlinikId)
                .OnDelete(DeleteBehavior.Restrict);

            entity.HasOne(v => v.Kullanici)
                .WithOne(u => u.Veteriner)
                .HasForeignKey<Veteriner>(v => v.KullaniciId)
                .OnDelete(DeleteBehavior.Restrict);
        });
    }

    private static void ConfigureUzmanlik(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<Uzmanlik>(entity =>
        {
            entity.ToTable("Uzmanliklar");

            entity.HasKey(u => u.Id);

            entity.Property(u => u.Ad).IsRequired().HasMaxLength(100);
            entity.Property(u => u.Aciklama).HasMaxLength(300);

            entity.HasIndex(u => u.Ad).IsUnique();
        });
    }

    private static void ConfigureVeterinerUzmanlik(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<VeterinerUzmanlik>(entity =>
        {
            entity.ToTable("VeterinerUzmanliklar");

            entity.HasKey(vu => new { vu.VeterinerId, vu.UzmanlikId });

            entity.HasOne(vu => vu.Veteriner)
                .WithMany(v => v.VeterinerUzmanliklar)
                .HasForeignKey(vu => vu.VeterinerId)
                .OnDelete(DeleteBehavior.Restrict);

            entity.HasOne(vu => vu.Uzmanlik)
                .WithMany(u => u.VeterinerUzmanliklar)
                .HasForeignKey(vu => vu.UzmanlikId)
                .OnDelete(DeleteBehavior.Restrict);
        });
    }

    private static void ConfigureVeterinerHizmet(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<VeterinerHizmet>(entity =>
        {
            entity.ToTable("VeterinerHizmetler");

            entity.HasKey(vh => new { vh.VeterinerId, vh.HizmetId });

            entity.HasOne(vh => vh.Veteriner)
                .WithMany(v => v.VeterinerHizmetler)
                .HasForeignKey(vh => vh.VeterinerId)
                .OnDelete(DeleteBehavior.Restrict);

            entity.HasOne(vh => vh.Hizmet)
                .WithMany(h => h.VeterinerHizmetler)
                .HasForeignKey(vh => vh.HizmetId)
                .OnDelete(DeleteBehavior.Restrict);
        });
    }

    private static void ConfigureCalismaSaati(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<CalismaSaati>(entity =>
        {
            entity.ToTable("CalismaSaatleri", t =>
            {
                t.HasCheckConstraint("CK_CalismaSaatleri_SaatAraligi", "[BitisSaati] > [BaslangicSaati]");
            });

            entity.HasKey(c => c.Id);

            entity.Property(c => c.Gun).HasConversion<int>();
            entity.Property(c => c.BaslangicSaati).HasColumnType("time(0)");
            entity.Property(c => c.BitisSaati).HasColumnType("time(0)");

            entity.HasIndex(c => new { c.VeterinerId, c.Gun });
            entity.HasIndex(c => new { c.VeterinerId, c.Gun, c.BaslangicSaati, c.BitisSaati }).IsUnique();

            entity.HasOne(c => c.Veteriner)
                .WithMany(v => v.CalismaSaatleri)
                .HasForeignKey(c => c.VeterinerId)
                .OnDelete(DeleteBehavior.Restrict);
        });
    }

    private static void ConfigureEvcilHayvanSahibi(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<EvcilHayvanSahibi>(entity =>
        {
            entity.ToTable("EvcilHayvanSahipleri");

            entity.HasKey(s => s.Id);

            entity.Property(s => s.KullaniciId).HasMaxLength(450);
            entity.Property(s => s.Ad).IsRequired().HasMaxLength(80);
            entity.Property(s => s.Soyad).IsRequired().HasMaxLength(80);
            entity.Property(s => s.Telefon).IsRequired().HasMaxLength(20);
            entity.Property(s => s.Eposta).IsRequired().HasMaxLength(150);
            entity.Property(s => s.Adres).HasMaxLength(300);
            entity.Property(s => s.OlusturulmaTarihi)
                .HasColumnType("datetime2(0)")
                .HasDefaultValueSql("SYSUTCDATETIME()");

            entity.HasIndex(s => s.Eposta).IsUnique();
            entity.HasIndex(s => s.KullaniciId)
                .IsUnique()
                .HasFilter("[KullaniciId] IS NOT NULL");

            entity.HasOne(s => s.Kullanici)
                .WithOne(u => u.EvcilHayvanSahibi)
                .HasForeignKey<EvcilHayvanSahibi>(s => s.KullaniciId)
                .OnDelete(DeleteBehavior.Restrict);
        });
    }

    private static void ConfigureEvcilHayvan(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<EvcilHayvan>(entity =>
        {
            entity.ToTable("EvcilHayvanlar", t =>
            {
                t.HasCheckConstraint("CK_EvcilHayvanlar_KiloKg", "[KiloKg] > 0");
            });

            entity.HasKey(e => e.Id);

            entity.Property(e => e.Ad).IsRequired().HasMaxLength(80);
            entity.Property(e => e.Tur).IsRequired().HasMaxLength(60);
            entity.Property(e => e.Irk).IsRequired().HasMaxLength(80);
            entity.Property(e => e.DogumTarihi).HasColumnType("date");
            entity.Property(e => e.KiloKg).HasPrecision(5, 2);
            entity.Property(e => e.FotografYolu).HasMaxLength(300);
            entity.Property(e => e.Notlar).HasMaxLength(500);
            entity.Property(e => e.OlusturulmaTarihi)
                .HasColumnType("datetime2(0)")
                .HasDefaultValueSql("SYSUTCDATETIME()");

            entity.HasIndex(e => new { e.EvcilHayvanSahibiId, e.Ad });

            entity.HasOne(e => e.EvcilHayvanSahibi)
                .WithMany(s => s.EvcilHayvanlar)
                .HasForeignKey(e => e.EvcilHayvanSahibiId)
                .OnDelete(DeleteBehavior.Restrict);
        });
    }

    private static void ConfigureAsiKaydi(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<AsiKaydi>(entity =>
        {
            entity.ToTable("AsiKayitlari", t =>
            {
                t.HasCheckConstraint(
                    "CK_AsiKayitlari_SonrakiDoz",
                    "[SonrakiDozTarihi] IS NULL OR [SonrakiDozTarihi] >= [YapildigiTarih]");
            });

            entity.HasKey(a => a.Id);

            entity.Property(a => a.AsiAdi).IsRequired().HasMaxLength(120);
            entity.Property(a => a.YapildigiTarih).HasColumnType("date");
            entity.Property(a => a.SonrakiDozTarihi).HasColumnType("date");
            entity.Property(a => a.Notlar).HasMaxLength(500);
            entity.Property(a => a.OlusturulmaTarihi)
                .HasColumnType("datetime2(0)")
                .HasDefaultValueSql("SYSUTCDATETIME()");

            entity.HasIndex(a => new { a.EvcilHayvanId, a.YapildigiTarih });
            entity.HasIndex(a => a.SonrakiDozTarihi);

            entity.HasOne(a => a.EvcilHayvan)
                .WithMany(e => e.AsiKayitlari)
                .HasForeignKey(a => a.EvcilHayvanId)
                .OnDelete(DeleteBehavior.Restrict);
        });
    }

    private static void ConfigureRandevu(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<Randevu>(entity =>
        {
            entity.ToTable("Randevular", t =>
            {
                t.HasCheckConstraint("CK_Randevular_TarihAraligi", "[BitisTarihSaat] > [BaslangicTarihSaat]");
                t.HasCheckConstraint("CK_Randevular_SureDakika", "[SureDakika] >= 5 AND [SureDakika] <= 480");
                t.HasCheckConstraint("CK_Randevular_Ucret", "[Ucret] >= 0");
            });

            entity.HasKey(r => r.Id);

            entity.Property(r => r.BaslangicTarihSaat).HasColumnType("datetime2(0)");
            entity.Property(r => r.BitisTarihSaat).HasColumnType("datetime2(0)");
            entity.Property(r => r.Ucret).HasPrecision(10, 2);
            entity.Property(r => r.Durum)
                .HasConversion<int>()
                .HasDefaultValue(RandevuDurumu.Bekliyor)
                .HasSentinel((RandevuDurumu)0);
            entity.Property(r => r.Aciklama).HasMaxLength(500);
            entity.Property(r => r.DurumNotu).HasMaxLength(500);
            entity.Property(r => r.OlusturulmaTarihi)
                .HasColumnType("datetime2(0)")
                .HasDefaultValueSql("SYSUTCDATETIME()");
            entity.Property(r => r.GuncellenmeTarihi).HasColumnType("datetime2(0)");

            entity.HasIndex(r => new { r.VeterinerId, r.BaslangicTarihSaat, r.BitisTarihSaat })
                .HasDatabaseName("IX_Randevular_Veteriner_TarihAraligi");

            // Aynı veterinerde aktif (Bekliyor veya Onaylandi) aynı başlangıç saatinde çift randevuyu veritabanı düzeyinde engeller.
            // Not: Farklı başlangıç saatlerindeki aralık çakışmaları uygulama servis katmanında kontrol edilecektir.
            var aktifRandevuDurumFiltresi =
                $"[{nameof(Randevu.Durum)}] IN ({(int)RandevuDurumu.Bekliyor}, {(int)RandevuDurumu.Onaylandi})";

            entity.HasIndex(r => new { r.VeterinerId, r.BaslangicTarihSaat })
                .IsUnique()
                .HasDatabaseName("UX_Randevular_Veteriner_AktifBaslangic")
                .HasFilter(aktifRandevuDurumFiltresi);

            entity.HasIndex(r => new { r.EvcilHayvanId, r.BaslangicTarihSaat });
            entity.HasIndex(r => new { r.HizmetId, r.Durum });

            entity.HasOne(r => r.EvcilHayvan)
                .WithMany(e => e.Randevular)
                .HasForeignKey(r => r.EvcilHayvanId)
                .OnDelete(DeleteBehavior.Restrict);

            entity.HasOne(r => r.Veteriner)
                .WithMany(v => v.Randevular)
                .HasForeignKey(r => r.VeterinerId)
                .OnDelete(DeleteBehavior.Restrict);

            entity.HasOne(r => r.Hizmet)
                .WithMany(h => h.Randevular)
                .HasForeignKey(r => r.HizmetId)
                .OnDelete(DeleteBehavior.Restrict);
        });
    }

    private static void ConfigureMuayeneNotu(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<MuayeneNotu>(entity =>
        {
            entity.ToTable("MuayeneNotlari");

            entity.HasKey(m => m.Id);

            entity.Property(m => m.Tani).IsRequired().HasMaxLength(300);
            entity.Property(m => m.Tedavi).IsRequired().HasMaxLength(1000);
            entity.Property(m => m.Recete).HasMaxLength(1000);
            entity.Property(m => m.HekimNotu).HasMaxLength(1000);
            entity.Property(m => m.OlusturulmaTarihi)
                .HasColumnType("datetime2(0)")
                .HasDefaultValueSql("SYSUTCDATETIME()");
            entity.Property(m => m.GuncellenmeTarihi).HasColumnType("datetime2(0)");

            entity.HasIndex(m => m.RandevuId).IsUnique();

            entity.HasOne(m => m.Randevu)
                .WithOne(r => r.MuayeneNotu)
                .HasForeignKey<MuayeneNotu>(m => m.RandevuId)
                .OnDelete(DeleteBehavior.Restrict);
        });
    }
}
