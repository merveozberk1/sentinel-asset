using System.Linq;
using Microsoft.EntityFrameworkCore;
using SentinelAsset.App.Models;
using SentinelAsset.App.Services;

namespace SentinelAsset.App.Data;

// Uygulama açılırken veritabanını hazırlar ve boşsa başlangıç verisini ekler.
public static class DbSeeder
{
    private static readonly string[] DefaultCategories =
    {
        "Bilgisayar", "Tablet", "Telefon", "Telsiz", "Kamera",
        "GPS Cihazı", "Ağ Cihazı", "Monitör", "Yazıcı", "Ölçüm Cihazı"
    };

    public static void Initialize()
    {
        using var db = new AppDbContext();

        // Bekleyen migration varsa uygular (tablolar yoksa oluşturur)
        db.Database.Migrate();

        // Hiç kullanıcı yoksa ilk yöneticiyi ekle
        if (!db.Users.Any())
        {
            db.Users.Add(new User
            {
                Username = "admin",
                PasswordHash = PasswordHasher.Hash("admin123"),
                FullName = "Sistem Yöneticisi"
            });
        }

        // Hiç kategori yoksa temel kategorileri ekle
        if (!db.EquipmentCategories.Any())
        {
            db.EquipmentCategories.AddRange(DefaultCategories.Select(n => new EquipmentCategory { Name = n }));
        }

        // Kategoriler veritabanına yazılsın ki örnek veri onları kullanabilsin
        db.SaveChanges();

        // Örnek personel, ekipman, zimmet ve bakım kayıtları (tablolar boşsa)
        DemoData.Seed(db);
        db.SaveChanges();

        // Eski kayıtları yeni alanlara uydur: kimlik no / ülke kodu olmayan personele örnek değer ver.
        var legacy = db.Personnel
            .Where(p => p.IdentityNumber == null || (p.Phone != null && p.PhoneCountryCode == null))
            .ToList();

        foreach (var p in legacy)
        {
            if (p.IdentityNumber == null)
            {
                p.IsTurkishCitizen = true;
                p.IdentityNumber = IdentityValidator.GenerateValidTc(p.Id);
            }
            if (p.Phone != null && p.PhoneCountryCode == null)
            {
                p.PhoneCountryCode = PhoneCountries.Turkey.Code;
                p.Phone = PhoneCountries.Normalize(p.Phone);
            }
        }
        db.SaveChanges();

        AttributeLegacyRecords(db);
    }

    // Tüm personel, ekipman, zimmet ve bakım kayıtlarını siler, örnek veriyi yeniden yükler.
    // Kullanıcılar ve kategoriler korunur (eksik varsayılan kategoriler geri eklenir).
    public static void ResetDemoData()
    {
        using var db = new AppDbContext();
        using var transaction = db.Database.BeginTransaction();   // Ya hepsi olur ya hiçbiri

        // Foreign key sırasına göre: önce başka tablolara bağlı olanlar
        db.MaintenanceRecords.ExecuteDelete();
        db.Assignments.ExecuteDelete();
        db.Equipment.ExecuteDelete();
        db.Personnel.ExecuteDelete();

        // Örnek veri varsayılan kategorileri kullanır; silinmiş olanları geri ekle
        var existing = db.EquipmentCategories.Select(c => c.Name.ToLower()).ToList();
        foreach (string name in DefaultCategories)
            if (!existing.Contains(name.ToLower()))
                db.EquipmentCategories.Add(new EquipmentCategory { Name = name });
        db.SaveChanges();

        DemoData.Seed(db);
        db.SaveChanges();
        AttributeLegacyRecords(db);

        transaction.Commit();
    }

    // Kullanıcı alanı eklenmeden önce oluşmuş (örnek) kayıtları ilk kullanıcıya (admin) atar.
    public static void AttributeLegacyRecords(AppDbContext db)
    {
        int? adminId = db.Users.OrderBy(u => u.Id).Select(u => (int?)u.Id).FirstOrDefault();
        if (adminId == null) return;

        db.Assignments.Where(a => a.AssignedByUserId == null)
            .ExecuteUpdate(s => s.SetProperty(a => a.AssignedByUserId, adminId));
        db.Assignments.Where(a => a.ReturnDate != null && a.ReturnedByUserId == null)
            .ExecuteUpdate(s => s.SetProperty(a => a.ReturnedByUserId, adminId));
        db.MaintenanceRecords.Where(m => m.CreatedByUserId == null)
            .ExecuteUpdate(s => s.SetProperty(m => m.CreatedByUserId, adminId));
        db.MaintenanceRecords.Where(m => m.CompletedDate != null && m.CompletedByUserId == null)
            .ExecuteUpdate(s => s.SetProperty(m => m.CompletedByUserId, adminId));
    }
}
