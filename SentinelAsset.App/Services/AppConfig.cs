using System;
using System.IO;
using System.Text.Json;
using Npgsql;

namespace SentinelAsset.App.Services;

// Uygulama ayarları. Bağlantı bilgisi şu sırayla aranır:
//  1) SENTINEL_DB ortam değişkeni
//  2) appsettings.json dosyası (ConnectionStrings:Default)
//  3) Yedek olarak geliştirme ortamının varsayılan değeri
public static class AppConfig
{
    private const string DefaultConnection =
        "Host=localhost;Port=5434;Database=sentinel_asset;Username=sentinel;Password=sentinel123";

    public static string ConnectionString { get; } = Load();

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

        try
        {
            string path = Path.Combine(AppContext.BaseDirectory, "appsettings.json");
            if (File.Exists(path))
            {
                using var doc = JsonDocument.Parse(File.ReadAllText(path));
                if (doc.RootElement.TryGetProperty("ConnectionStrings", out var strings) &&
                    strings.TryGetProperty("Default", out var value))
                {
                    string? text = value.GetString();
                    if (!string.IsNullOrWhiteSpace(text)) return text;
                }
            }
        }
        catch (Exception)
        {
            // Dosya bozuksa varsayılana düş
        }

        return DefaultConnection;
    }
}
