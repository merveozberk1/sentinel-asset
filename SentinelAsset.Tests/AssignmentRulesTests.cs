using SentinelAsset.App.Data;
using SentinelAsset.App.Models;
using SentinelAsset.App.Services;

namespace SentinelAsset.Tests;

// Zimmet ve iade iş kuralları
public class AssignmentRulesTests : DatabaseTestBase
{
    [Fact]
    public void Baslangic_verisi_dashboard_sayilarini_verir()
    {
        using var db = new AppDbContext();
        var counts = db.Equipment.GroupBy(e => e.Status).Select(g => new { g.Key, N = g.Count() })
            .ToDictionary(x => x.Key, x => x.N);

        Assert.Equal(30, db.Equipment.Count());
        Assert.Equal(13, counts[EquipmentStatus.Zimmetli]);
        Assert.Equal(12, counts[EquipmentStatus.Depoda]);
        Assert.Equal(2, counts[EquipmentStatus.Bakimda]);
        Assert.Equal(3, counts[EquipmentStatus.Arizali]);
    }

    [Fact]
    public void Devir_gecmisi_korur()
    {
        // EQ-0027: iade al, sonra başka personele zimmetle
        var iade = AssignmentService.Return(OpenAssignmentId("EQ-0027"), Today);
        Assert.True(iade.Ok, iade.Message);
        Assert.Equal(EquipmentStatus.Depoda, StatusOf("EQ-0027"));

        var zimmet = AssignmentService.Assign(EquipmentId("EQ-0027"), PersonId("P-002"), Today, "Devir");
        Assert.True(zimmet.Ok, zimmet.Message);
        Assert.Equal(EquipmentStatus.Zimmetli, StatusOf("EQ-0027"));

        using var db = new AppDbContext();
        var rows = db.Assignments.Where(a => a.Equipment!.Code == "EQ-0027").ToList();
        Assert.Equal(3, rows.Count);                                    // eski + iade edilen + yeni: hiçbiri silinmedi
        Assert.Contains(rows, a => a.AssignedByUserId != null && a.ReturnedByUserId != null);   // işlemi yapan kullanıcı kaydedildi
    }

    [Fact]
    public void Zaten_zimmetli_ekipman_tekrar_zimmetlenemez()
    {
        var sonuc = AssignmentService.Assign(EquipmentId("EQ-0001"), PersonId("P-004"), Today, null);
        Assert.False(sonuc.Ok);
        Assert.Contains("zaten", sonuc.Message);
    }

    [Theory]
    [InlineData("EQ-0015")]   // Arızalı
    [InlineData("EQ-0013")]   // Bakımda
    public void Bakimda_veya_arizali_ekipman_zimmetlenemez(string code)
    {
        var sonuc = AssignmentService.Assign(EquipmentId(code), PersonId("P-004"), Today, null);
        Assert.False(sonuc.Ok);
    }

    [Fact]
    public void Pasif_personele_zimmet_verilemez()
    {
        using (var db = new AppDbContext())
        {
            db.Personnel.First(p => p.RegistrationNo == "P-008").IsActive = false;
            db.SaveChanges();
        }

        var sonuc = AssignmentService.Assign(EquipmentId("EQ-0020"), PersonId("P-008"), Today, null);
        Assert.False(sonuc.Ok);
        Assert.Contains("Pasif", sonuc.Message);
    }

    [Fact]
    public void Gelecek_tarihli_zimmet_ve_iade_reddedilir()
    {
        var zimmet = AssignmentService.Assign(EquipmentId("EQ-0020"), PersonId("P-004"), Today.AddDays(1), null);
        Assert.False(zimmet.Ok);
        Assert.True(zimmet.IsDateError);

        var iade = AssignmentService.Return(OpenAssignmentId("EQ-0001"), Today.AddDays(2));
        Assert.False(iade.Ok);
        Assert.True(iade.IsDateError);
    }

    [Fact]
    public void Iade_tarihi_zimmet_tarihinden_once_olamaz()
    {
        var sonuc = AssignmentService.Return(OpenAssignmentId("EQ-0001"), Today.AddDays(-1000));
        Assert.False(sonuc.Ok);
        Assert.True(sonuc.IsDateError);
    }

    [Fact]
    public void Zimmet_tarihi_son_iade_tarihinden_once_olamaz()
    {
        using var db = new AppDbContext();
        int id = EquipmentId("EQ-0018");   // Depoda, iade edilmiş geçmişi var
        DateTime lastReturn = db.Assignments.Where(a => a.EquipmentId == id && a.ReturnDate != null).Max(a => a.ReturnDate)!.Value;

        var sonuc = AssignmentService.Assign(id, PersonId("P-004"), lastReturn.AddDays(-1), null);
        Assert.False(sonuc.Ok);
        Assert.True(sonuc.IsDateError);
    }

    [Fact]
    public void Zaten_iade_alinmis_zimmet_tekrar_iade_alinamaz()
    {
        int id = OpenAssignmentId("EQ-0002");
        Assert.True(AssignmentService.Return(id, Today).Ok);
        Assert.False(AssignmentService.Return(id, Today).Ok);
    }
}
