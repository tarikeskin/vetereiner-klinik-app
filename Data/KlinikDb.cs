using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;
using VeterinerKlinigi.Models;

namespace VeterinerKlinigi.Data;

public sealed class KlinikDb(DbContextOptions<KlinikDb> options) : IdentityDbContext<IdentityUser>(options)
{
    public DbSet<Hizmet> Hizmetler => Set<Hizmet>();
    public DbSet<KlinikGunu> KlinikGunleri => Set<KlinikGunu>();
    public DbSet<Veteriner> Veterinerler => Set<Veteriner>();
    public DbSet<HizmetSaati> HizmetSaatleri => Set<HizmetSaati>();
    public DbSet<EvcilHayvan> EvcilHayvanlar => Set<EvcilHayvan>();
    public DbSet<EvcilHayvanFotografi> EvcilHayvanFotograflari => Set<EvcilHayvanFotografi>();
    public DbSet<AsiKaydi> AsiKayitlari => Set<AsiKaydi>();
    public DbSet<Randevu> Randevular => Set<Randevu>();
    public DbSet<RandevuBildirimi> RandevuBildirimleri => Set<RandevuBildirimi>();
    public DbSet<RandevuHazirlikMaddesi> RandevuHazirlikMaddeleri => Set<RandevuHazirlikMaddesi>();
    public DbSet<ZiyaretPlani> ZiyaretPlanlari => Set<ZiyaretPlani>();
    public DbSet<McpErisimAnahtari> McpErisimAnahtarlari => Set<McpErisimAnahtari>();

    protected override void OnModelCreating(ModelBuilder builder)
    {
        base.OnModelCreating(builder);
        builder.Entity<McpErisimAnahtari>().HasKey(anahtar => anahtar.UyeId);
        builder.Entity<McpErisimAnahtari>().HasIndex(anahtar => anahtar.AnahtarOzeti).IsUnique();
        builder.Entity<McpErisimAnahtari>().HasOne<IdentityUser>().WithOne()
            .HasForeignKey<McpErisimAnahtari>(anahtar => anahtar.UyeId).OnDelete(DeleteBehavior.Cascade);
        builder.Entity<ZiyaretPlani>().HasKey(plan => plan.UyeId);
        builder.Entity<ZiyaretPlani>().HasOne<IdentityUser>().WithOne()
            .HasForeignKey<ZiyaretPlani>(plan => plan.UyeId).OnDelete(DeleteBehavior.Cascade);
        builder.Entity<ZiyaretPlani>().HasOne<Hizmet>().WithMany()
            .HasForeignKey(plan => plan.HizmetId).OnDelete(DeleteBehavior.Cascade);
        builder.Entity<Veteriner>().HasOne<IdentityUser>().WithOne()
            .HasForeignKey<Veteriner>(hekim => hekim.KullaniciId).OnDelete(DeleteBehavior.SetNull);
        builder.Entity<Randevu>().HasOne(r => r.EvcilHayvan).WithMany()
            .HasForeignKey(r => r.EvcilHayvanId).OnDelete(DeleteBehavior.Restrict);
        builder.Entity<Randevu>().HasOne(r => r.Hizmet).WithMany()
            .HasForeignKey(r => r.HizmetId).OnDelete(DeleteBehavior.Restrict);
        builder.Entity<Randevu>().HasOne(r => r.Veteriner).WithMany()
            .HasForeignKey(r => r.VeterinerId).OnDelete(DeleteBehavior.Restrict);
        builder.Entity<Randevu>().HasIndex(r => new { r.VeterinerId, r.Baslangic });
        builder.Entity<Randevu>().HasIndex(r => new { r.EvcilHayvanId, r.Baslangic });
        builder.Entity<RandevuBildirimi>().HasKey(bildirim => new { bildirim.RandevuId, bildirim.Durum });
        builder.Entity<RandevuBildirimi>().HasOne(bildirim => bildirim.Randevu).WithMany(r => r.Bildirimler)
            .HasForeignKey(bildirim => bildirim.RandevuId).OnDelete(DeleteBehavior.Cascade);
        builder.Entity<RandevuHazirlikMaddesi>().HasOne(madde => madde.Randevu).WithMany(r => r.HazirlikMaddeleri)
            .HasForeignKey(madde => madde.RandevuId).OnDelete(DeleteBehavior.Cascade);
        builder.Entity<EvcilHayvanFotografi>().HasKey(fotograf => fotograf.EvcilHayvanId);
        builder.Entity<EvcilHayvanFotografi>().HasOne<EvcilHayvan>().WithOne()
            .HasForeignKey<EvcilHayvanFotografi>(fotograf => fotograf.EvcilHayvanId).OnDelete(DeleteBehavior.Cascade);
        builder.Entity<EvcilHayvan>().HasOne(hayvan => hayvan.Sahip).WithMany()
            .HasForeignKey(hayvan => hayvan.SahipId).OnDelete(DeleteBehavior.Restrict);
        builder.Entity<AsiKaydi>().HasOne(kayit => kayit.EvcilHayvan).WithMany(hayvan => hayvan.AsiKayitlari)
            .HasForeignKey(kayit => kayit.EvcilHayvanId).OnDelete(DeleteBehavior.Cascade);
        builder.Entity<KlinikGunu>().HasKey(k => k.Gun);
        builder.Entity<KlinikGunu>().Property(k => k.Gun).ValueGeneratedNever();
        builder.Entity<KlinikGunu>().HasData(Hafta.Gunler.Take(5).Select(gun =>
            new KlinikGunu { Gun = gun, Acilis = new(9, 0), Kapanis = new(18, 0) }));
        builder.Entity<HizmetSaati>().HasOne<Veteriner>().WithMany().HasForeignKey(s => s.VeterinerId);
        builder.Entity<HizmetSaati>().HasOne<Hizmet>().WithMany().HasForeignKey(s => s.HizmetId);
        builder.Entity<Hizmet>().HasData(
            new Hizmet { Id = 1, Ad = "Genel muayene", Aciklama = "Veteriner hekimle düzenli sağlık kontrolü.", SureDakika = 30, Ucret = 900 },
            new Hizmet { Id = 2, Ad = "Aşı", Aciklama = "Aşı uygulaması ve sonraki dozun planlanması.", SureDakika = 20, Ucret = 700 },
            new Hizmet { Id = 3, Ad = "Diş temizliği", Aciklama = "Ağız ve diş sağlığına yönelik bakım.", SureDakika = 45, Ucret = 1500 });
    }
}
