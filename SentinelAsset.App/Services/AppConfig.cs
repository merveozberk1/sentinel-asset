using System;
using System.IO;
using System.Text.Json;
using Npgsql;

namespace SentinelAsset.App.Services;

// Uygulama ayarları. Bağlantı bilgisi şu sırayla aranır:
//  1) SENTINEL_DB ortam değişkeni
//  2) appsettings.json dosyası (ConnectionStrings:Default)
//
// GÜVENLİK: Kodun içinde varsayılan bir şifre YOKTUR. appsettings.json dosyası git'e (GitHub'a) gönderilmez;
// yeni bir bilgisayarda appsettings.example.json dosyasını appsettings.json olarak kopyalayıp şifreyi yazın.
public static class AppConfig
{
    private static string? _connectionString;

    // Tembel okunur: ayar dosyası sonradan oluşturulursa "Tekrar Dene" ile uygulama düzelir.
    public static string ConnectionString => _connectionString ??= Load();

    // Yapılandırmada tanımlı bağlantıyı (önbelleğe almadan) okur. Testler bunu kullanarak ayrı bir test veritabanı türetir.
    public static string ReadConfiguredConnectionString() => Load();

    // SADECE TESTLER İÇİN: uygulamanın kullanacağı bağlantıyı değiştirir.
    public static void OverrideForTests(string connectionString) => _connectionString = connectionString;

    // Ekranda gösterilecek bağlantı özeti (şifresiz): "localhost:5434 · sentinel_asset"
    public static string DatabaseTarget
    {
        get
        {
            try
            {
                var b = new NpgsqlConnectionStringBuilder(ConnectionString);
                return $"{b.Host}:{b.Port} · {b.Database}";
            }
            catch (Exception)
            {
                return "-";
            }
        }
    }

    private static string Load()
    {
        string? fromEnv = Environment.GetEnvironmentVariable("SENTINEL_DB");
        if (!string.IsNullOrWhiteSpace(fromEnv)) return fromEnv;

        string path = Path.Combine(AppContext.BaseDirectory, "appsettings.json");
        if (File.Exists(path))
        {
            try
            {
                using var doc = JsonDocument.Parse(File.ReadAllText(path));
                if (doc.RootElement.TryGetProperty("ConnectionStrings", out var strings) &&
                    strings.TryGetProperty("Default", out var value))
                {
                    string? text = value.GetString();
                    if (!string.IsNullOrWhiteSpace(text)) return text;
                }
            }
            catch (JsonException)
            {
                throw new InvalidOperationException("appsettings.json dosyası okunamadı (JSON biçimi bozuk).");
            }
        }

        throw new InvalidOperationException(
            "Veritabanı bağlantı ayarı bulunamadı. SentinelAsset.App klasöründeki appsettings.example.json dosyasını " +
            "appsettings.json olarak kopyalayıp şifreyi yazın (veya SENTINEL_DB ortam değişkenini ayarlayın).");
    }
}
