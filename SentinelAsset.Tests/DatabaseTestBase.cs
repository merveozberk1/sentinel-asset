using SentinelAsset.App.Data;
using SentinelAsset.App.Models;

namespace SentinelAsset.Tests;

// Veritabanı kullanan testlerin ortak tabanı. xUnit her test için yeni bir örnek oluşturur,
// bu yüzden her test temiz örnek veriyle başlar.
[Collection("Veritabani")]
public abstract class DatabaseTestBase
{
    protected static DateTime Today => DateTime.Today;

    protected DatabaseTestBase()
    {
        TestDatabase.Reset();
    }

    protected static EquipmentStatus StatusOf(string code)
    {
        using var db = new AppDbContext();
        return db.Equipment.First(e => e.Code == code).Status;
    }

    protected static int EquipmentId(string code)
    {
        using var db = new AppDbContext();
        return db.Equipment.First(e => e.Code == code).Id;
    }

    protected static int PersonId(string registrationNo)
    {
        using var db = new AppDbContext();
        return db.Personnel.First(p => p.RegistrationNo == registrationNo).Id;
    }

    protected static int OpenAssignmentId(string code)
    {
        using var db = new AppDbContext();
        return db.Assignments.First(a => a.Equipment!.Code == code && a.ReturnDate == null).Id;
    }
}

// Aynı veritabanını kullanan testler birbirinden bağımsız ama sırayla çalışsın (paralel değil).
[CollectionDefinition("Veritabani", DisableParallelization = true)]
public class DatabaseCollection { }
