using Microsoft.EntityFrameworkCore;
using SentinelAsset.App.Data;
using SentinelAsset.App.Models;

namespace SentinelAsset.Tests;

// Kurallar sadece C# kodunda değil, veritabanının kendisinde de korunuyor mu?
public class DatabaseConstraintTests : DatabaseTestBase
{
    [Fact]
    public void Ayni_ekipmana_ikinci_acik_zimmet_veritabanında_reddedilir()
    {
        using var db = new AppDbContext();
        db.Assignments.Add(new Assignment { EquipmentId = EquipmentId("EQ-0001"), PersonnelId = PersonId("P-005"), AssignedDate = Today });
        Assert.Throws<DbUpdateException>(() => db.SaveChanges());
    }

    [Fact]
    public void Zimmet_gecmisi_olan_ekipman_silinemez()
    {
        using var db = new AppDbContext();
        db.Equipment.Remove(db.Equipment.First(e => e.Code == "EQ-0001"));
        Assert.Throws<DbUpdateException>(() => db.SaveChanges());
    }

    [Fact]
    public void Zimmet_gecmisi_olan_personel_silinemez()
    {
        using var db = new AppDbContext();
        db.Personnel.Remove(db.Personnel.First(p => p.RegistrationNo == "P-001"));
        Assert.Throws<DbUpdateException>(() => db.SaveChanges());
    }

    [Fact]
    public void Ekipmani_olan_kategori_silinemez()
    {
        using var db = new AppDbContext();
        db.EquipmentCategories.Remove(db.EquipmentCategories.First(c => c.Name == "Bilgisayar"));
        Assert.Throws<DbUpdateException>(() => db.SaveChanges());
    }

    [Fact]
    public void Ayni_ekipman_kodu_ve_seri_numarasi_eklenemez()
    {
        using (var db = new AppDbContext())
        {
            db.Equipment.Add(new Equipment { Code = "EQ-0001", Name = "x", SerialNumber = "BASKA-SERI", CategoryId = 1 });
            Assert.Throws<DbUpdateException>(() => db.SaveChanges());
        }
        using (var db = new AppDbContext())
        {
            db.Equipment.Add(new Equipment { Code = "EQ-9999", Name = "x", SerialNumber = "23891839", CategoryId = 1 });   // EQ-0027'nin seri no'su
            Assert.Throws<DbUpdateException>(() => db.SaveChanges());
        }
    }

    [Fact]
    public void Veri_tutarlidir_durum_ile_zimmet_ve_bakim_kayitlari_uyusur()
    {
        using var db = new AppDbContext();

        // Durumu Zimmetli olan her ekipmanın açık zimmeti var
        Assert.Empty(db.Equipment.Where(e => e.Status == EquipmentStatus.Zimmetli &&
            !db.Assignments.Any(a => a.EquipmentId == e.Id && a.ReturnDate == null)));

        // Depoda olan hiçbir ekipmanın açık zimmeti yok
        Assert.Empty(db.Equipment.Where(e => e.Status == EquipmentStatus.Depoda &&
            db.Assignments.Any(a => a.EquipmentId == e.Id && a.ReturnDate == null)));

        // Bakımda / Arızalı olan her ekipmanın açık bakım kaydı var
        Assert.Empty(db.Equipment.Where(e => (e.Status == EquipmentStatus.Bakimda || e.Status == EquipmentStatus.Arizali) &&
            !db.MaintenanceRecords.Any(m => m.EquipmentId == e.Id && m.Status != MaintenanceStatus.Tamamlandi)));
    }

    [Fact]
    public void Ornek_veriyi_sifirlama_silinen_varsayilan_kategoriyi_geri_getirir_ve_ozel_kategoriyi_korur()
    {
        using (var db = new AppDbContext())
        {
            db.MaintenanceRecords.ExecuteDelete();
            db.Assignments.ExecuteDelete();
            db.Equipment.ExecuteDelete();
            db.EquipmentCategories.Remove(db.EquipmentCategories.First(c => c.Name == "Telsiz"));
            db.EquipmentCategories.Add(new EquipmentCategory { Name = "Özel Kategori" });
            db.Personnel.Add(new Personnel { RegistrationNo = "P-900", FirstName = "Test", LastName = "Kişi", Department = "X" });
            db.SaveChanges();
        }

        DbSeeder.ResetDemoData();

        using var after = new AppDbContext();
        Assert.True(after.EquipmentCategories.Any(c => c.Name == "Telsiz"));
        Assert.True(after.EquipmentCategories.Any(c => c.Name == "Özel Kategori"));
        Assert.False(after.Personnel.Any(p => p.RegistrationNo == "P-900"));
        Assert.Equal(30, after.Equipment.Count());
    }
}
