using System.Linq;
using Microsoft.EntityFrameworkCore;
using SentinelAsset.App.Models;
using SentinelAsset.App.Services;

namespace SentinelAsset.App.Data;

// Uygulama açılırken veritabanını hazırlar ve boşsa başlangıç verisini ekler.
public static class DbSeeder
{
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
            string[] names =
            {
                "Bilgisayar", "Tablet", "Telefon", "Telsiz", "Kamera",
                "GPS Cihazı", "Ağ Cihazı", "Monitör", "Yazıcı", "Ölçüm Cihazı"
            };
            db.EquipmentCategories.AddRange(names.Select(n => new EquipmentCategory { Name = n }));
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
    }
}
