using Microsoft.EntityFrameworkCore;
using Npgsql;
using SentinelAsset.App.Data;
using SentinelAsset.App.Models;
using SentinelAsset.App.Services;

namespace SentinelAsset.Tests;

// Testler gerçek veritabanına DOKUNMAZ: ayrı bir "..._test" veritabanı kullanılır.
// Test oturumunun başında bu veritabanı silinip yeniden oluşturulur.
//
// Bağlantı: SENTINEL_TEST_DB ortam değişkeni varsa o, yoksa uygulamanın appsettings.json bağlantısı alınır
// ve veritabanı adı "sentinel_test" yapılır (şifre kodda tutulmaz).
public static class TestDatabase
{
    public const string TestUserPassword = "test-sifresi-123";

    // Hash'i bir kez hesaplayıp her testte yeniden kullanırız (600.000 tekrar her seferinde hesaplanırsa testler yavaşlar).
    private static readonly string TestUserHash = PasswordHasher.Hash(TestUserPassword);

    static TestDatabase()
    {
        string connection = Environment.GetEnvironmentVariable("SENTINEL_TEST_DB") ?? DeriveFromAppSettings();

        var target = new NpgsqlConnectionStringBuilder(connection);
        string testDb = target.Database ?? "";

        // GÜVENLİK KORUMASI: Gerçek veritabanını yanlışlıkla silmemek için adı "_test" ile bitmeli.
        if (!testDb.EndsWith("_test", StringComparison.OrdinalIgnoreCase))
            throw new InvalidOperationException(
                $"Test veritabanı adı \"_test\" ile bitmeli (şu an: \"{testDb}\"). Gerçek veritabanını silmemek için testler durduruldu.");

        // Uygulamanın bundan sonra kullanacağı bağlantı: test veritabanı. (Herhangi bir AppDbContext'ten ÖNCE ayarlanır.)
        AppConfig.OverrideForTests(connection);

        // Bakım veritabanına ("postgres") bağlanıp test veritabanını sıfırdan oluştur
        var admin = new NpgsqlConnectionStringBuilder(connection) { Database = "postgres", Pooling = false };
        using (var conn = new NpgsqlConnection(admin.ConnectionString))
        {
            conn.Open();
            Run(conn, $"DROP DATABASE IF EXISTS \"{testDb}\" WITH (FORCE)");
            Run(conn, $"CREATE DATABASE \"{testDb}\"");
        }

        DbSeeder.Initialize();   // Migration'ları uygula + ilk veriyi yükle (sıfırdan kurulum testi de olur)
    }

    private static void Run(NpgsqlConnection conn, string sql)
    {
        using var cmd = new NpgsqlCommand(sql, conn);
        cmd.ExecuteNonQuery();
    }

    private static string DeriveFromAppSettings()
    {
        string configured = AppConfig.ReadConfiguredConnectionString();
        return new NpgsqlConnectionStringBuilder(configured) { Database = "sentinel_test" }.ConnectionString;
    }

    // Her testin başında çağrılır: örnek veri sabit hâline dönsün, giriş yapmış kullanıcı olsun.
    // Kullanıcılar da sıfırlanır: önceki testin değiştirdiği şifre / sildiği kullanıcı bir sonraki testi etkilemez.
    public static void Reset()
    {
        using (var db = new AppDbContext())
        {
            // Kullanıcılara bağlı kayıtlar önce silinir (foreign key), sonra kullanıcılar
            db.MaintenanceRecords.ExecuteDelete();
            db.Assignments.ExecuteDelete();
            db.Users.ExecuteDelete();

            db.Users.Add(new User { Username = "test", FullName = "Test Kullanıcı", PasswordHash = TestUserHash });
            db.SaveChanges();
        }

        DbSeeder.ResetDemoData();

        using var db2 = new AppDbContext();
        Session.CurrentUser = db2.Users.OrderBy(u => u.Id).First();
    }
}
