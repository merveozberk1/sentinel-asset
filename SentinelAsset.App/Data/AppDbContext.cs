using Microsoft.EntityFrameworkCore;
using SentinelAsset.App.Models;

namespace SentinelAsset.App.Data;

public class AppDbContext : DbContext
{
    // Her DbSet veritabanında bir tabloya karşılık gelir.
    public DbSet<User> Users => Set<User>();
    public DbSet<Personnel> Personnel => Set<Personnel>();
    public DbSet<EquipmentCategory> EquipmentCategories => Set<EquipmentCategory>();
    public DbSet<Equipment> Equipment => Set<Equipment>();
    public DbSet<Assignment> Assignments => Set<Assignment>();
    public DbSet<MaintenanceRecord> MaintenanceRecords => Set<MaintenanceRecord>();

    // Bağlantı adresi. Docker'daki PostgreSQL'imiz 5434 portunda çalışıyor.
    protected override void OnConfiguring(DbContextOptionsBuilder options)
    {
        options.UseNpgsql("Host=localhost;Port=5434;Database=sentinel_asset;Username=sentinel;Password=sentinel123");
    }

    // Tablo kuralları: benzersizlik, enum'ların yazı olarak saklanması, silme davranışı
    protected override void OnModelCreating(ModelBuilder b)
    {
        b.Entity<User>().HasIndex(x => x.Username).IsUnique();

        b.Entity<Personnel>(p =>
        {
            p.HasIndex(x => x.RegistrationNo).IsUnique();
            p.HasIndex(x => x.IdentityNumber).IsUnique();   // Boş (NULL) olanlar birbiriyle çakışmaz
        });

        b.Entity<EquipmentCategory>().HasIndex(x => x.Name).IsUnique();

        b.Entity<Equipment>(e =>
        {
            e.HasIndex(x => x.Code).IsUnique();
            e.HasIndex(x => x.SerialNumber).IsUnique();
            e.Property(x => x.Status).HasConversion<string>().HasMaxLength(20);
            e.Property(x => x.Criticality).HasConversion<string>().HasMaxLength(20);
            e.Property(x => x.CreatedAt).HasColumnType("timestamp");

            // Kategorisi olan ekipman varken kategori silinemesin
            e.HasOne(x => x.Category).WithMany(c => c.Equipment)
                .HasForeignKey(x => x.CategoryId)
                .OnDelete(DeleteBehavior.Restrict);
        });

        b.Entity<Assignment>(a =>
        {
            a.Property(x => x.AssignedDate).HasColumnType("timestamp");
            a.Property(x => x.ReturnDate).HasColumnType("timestamp");

            // Zimmet geçmişi olan ekipman/personel silinemesin (geçmiş korunsun)
            a.HasOne(x => x.Equipment).WithMany(e => e.Assignments)
                .HasForeignKey(x => x.EquipmentId)
                .OnDelete(DeleteBehavior.Restrict);
            a.HasOne(x => x.Personnel).WithMany(p => p.Assignments)
                .HasForeignKey(x => x.PersonnelId)
                .OnDelete(DeleteBehavior.Restrict);
        });

        b.Entity<MaintenanceRecord>(m =>
        {
            m.Property(x => x.Type).HasConversion<string>().HasMaxLength(20);
            m.Property(x => x.Status).HasConversion<string>().HasMaxLength(20);
            m.Property(x => x.RecordDate).HasColumnType("timestamp");
            m.Property(x => x.CompletedDate).HasColumnType("timestamp");

            m.HasOne(x => x.Equipment).WithMany(e => e.MaintenanceRecords)
                .HasForeignKey(x => x.EquipmentId)
                .OnDelete(DeleteBehavior.Restrict);
        });
    }
}
