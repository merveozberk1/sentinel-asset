# Sentinel Asset

Teknik ekipman ve zimmet yönetimi için masaüstü otomasyonu. Kurumdaki ekipmanların envanterini, kimde olduğunu,
zimmet / iade geçmişini ve bakım / arıza kayıtlarını takip eder.

> Ders projesi. C# + Avalonia UI + Entity Framework Core + PostgreSQL. macOS, Windows ve Linux'ta çalışır.

## Özellikler

- **Giriş:** Kullanıcı adı ve şifre (şifreler hash olarak saklanır), şifre değiştirme
- **Dashboard:** Toplam / zimmetli / depoda / bakımda / arızalı ekipman sayıları ve son işlemler (kimin yaptığıyla)
- **Ekipmanlar:** Ekleme, düzenleme, silme, arama, kategori ve durum filtresi, **QR kod** üretme (PNG olarak kaydetme)
- **Ekipman kartı:** Tek ekranda durum, kimde olduğu, tüm zimmet geçmişi, bakım geçmişi ve hızlı zimmet / iade. "Kod ile bul" kutusuna ekipman kodunu yazıp Enter'a basmak (veya QR okuyucuyla okutmak) kartı açar
- **Personeller:** Ekleme, düzenleme, silme, arama; T.C. kimlik no (algoritmayla doğrulanır) veya pasaport no; ülke koduyla telefon doğrulama; detay sayfasında üzerindeki ekipmanlar ve geçmiş
- **Zimmet işlemleri:** Zimmetleme ve iade, geçmiş korunur (kayıt silinmez); **Zimmet Tutanağı (PDF)** imza alanlarıyla
- **Bakım / arıza:** Kayıt açma, bakıma alma, tamamlama; ekipman durumu otomatik güncellenir
- **Raporlar:** Doğrudan SQL sorgularıyla üretilen 5 rapor (sorgu ekranda görülebilir); **Excel** ve **PDF** olarak aktarma
- **Ayarlar:** Şifre değiştirme, kategori yönetimi, sistem bilgisi, örnek veriyi sıfırlama

## İş kuralları (C# tarafında denetlenir)

- Bir ekipman aynı anda yalnızca bir personele zimmetlenebilir.
- Bakımda veya arızalı ekipman zimmetlenemez; pasif personele zimmet verilemez.
- İade edilince zimmet kaydı silinmez, `ReturnDate` doldurulur: geçmiş kaybolmaz.
- Zimmet / bakım geçmişi olan ekipman ve zimmet geçmişi olan personel silinemez; ekipmanı olan kategori silinemez.
- Üzerinde ekipman olan personel Pasif yapılamaz.
- Zimmet / iade / bakım işlemlerinin tarihi gelecekte olamaz ve tarihler birbiriyle tutarlı olmalıdır.
- Ekipman durumu (Depoda, Zimmetli, Bakımda, Arızalı) zimmet ve bakım işlemleriyle otomatik değişir.

## Gereksinimler

- [.NET 10 SDK](https://dotnet.microsoft.com/download/dotnet/10.0)
- [Docker Desktop](https://www.docker.com/products/docker-desktop/) (PostgreSQL için)
- Git

## Kurulum

**1. PostgreSQL'i Docker'da başlat** (tek satır):

```bash
docker run -d --name sentinel-postgres -e POSTGRES_USER=sentinel -e POSTGRES_PASSWORD=sentinel123 -e POSTGRES_DB=sentinel_asset -p 5434:5432 -v sentinel_pgdata:/var/lib/postgresql/data postgres:16
```

> Port olarak `5434` seçildi, çünkü makinede başka bir PostgreSQL 5432'yi kullanıyor olabilir.
> Container daha sonra durursa: `docker start sentinel-postgres`

**2. Projeyi indir ve çalıştır:**

```bash
git clone <depo-adresi>
cd "SENTINEL ASSET"
dotnet run --project SentinelAsset.App
```

İlk çalıştırmada uygulama tabloları kendisi oluşturur ve örnek veriyi (30 ekipman, 8 personel, zimmet ve bakım kayıtları) yükler.

**3. Giriş bilgisi:**

| Kullanıcı adı | Şifre |
|---|---|
| `admin` | `admin123` |

(Giriş yaptıktan sonra **Ayarlar** sayfasından değiştirebilirsiniz.)

## Ayarlar

Veritabanı bağlantısı `SentinelAsset.App/appsettings.json` dosyasındadır:

```json
{
  "ConnectionStrings": {
    "Default": "Host=localhost;Port=5434;Database=sentinel_asset;Username=sentinel;Password=sentinel123"
  }
}
```

Dosyaya dokunmadan değiştirmek için `SENTINEL_DB` ortam değişkeni de kullanılabilir (dosyadan önceliklidir):

```bash
SENTINEL_DB="Host=...;Port=...;Database=...;Username=...;Password=..." dotnet run --project SentinelAsset.App
```

Veritabanına ulaşılamazsa uygulama çökmez; "Veritabanına bağlanılamadı" ekranı ve **Tekrar Dene** butonu gösterilir.

## Veritabanı

6 tablo: `Users`, `Personnel`, `EquipmentCategories`, `Equipment`, `Assignments`, `MaintenanceRecords`.

- İlişki şeması (ER diyagramı): [`docs/er-diyagram.md`](docs/er-diyagram.md)
- Tabloları oluşturan SQL: [`sql/01_tablolar.sql`](sql/01_tablolar.sql)
- Örnek sorgular (SELECT, JOIN, GROUP BY, HAVING, INSERT, UPDATE, DELETE, transaction): [`sql/02_sorgular.sql`](sql/02_sorgular.sql)

```bash
docker exec -i sentinel-postgres psql -U sentinel -d sentinel_asset < sql/02_sorgular.sql
```

Günlük işlemlerde Entity Framework Core (LINQ) kullanılır; kodda sorgunun SQL karşılığı yorum olarak yazılıdır.
**Raporlar** sayfası ise SQL'i doğrudan çalıştırır.

## Proje yapısı

```
SentinelAsset.App/
├── Models/        Veritabanı tablolarına karşılık gelen sınıflar (Equipment, Assignment...)
├── Data/          AppDbContext (EF Core), başlangıç / örnek veri
├── Migrations/    Veritabanı şeması sürümleri (EF Core migration)
├── Services/      İş kuralları ve yardımcılar (zimmet servisi, doğrulama, PDF/Excel, QR)
├── ViewModels/    Ekran mantığı (MVVM)
└── Views/         Avalonia ekranları (.axaml)
sql/               Tablo ve sorgu SQL dosyaları
docs/              ER diyagramı
```

## Geliştirme

```bash
dotnet build                                   # Derle
dotnet run --project SentinelAsset.App         # Çalıştır

# Modelde değişiklik yaptıysanız yeni migration oluşturun (uygulama açılışta kendisi uygular):
dotnet tool install --global dotnet-ef
dotnet ef migrations add DegisiklikAdi --project SentinelAsset.App
```

## Sorun giderme

| Sorun | Çözüm |
|---|---|
| "Veritabanına bağlanılamadı" ekranı | Docker Desktop'ı açın, `docker ps` ile `sentinel-postgres`'in çalıştığını kontrol edin, gerekirse `docker start sentinel-postgres` |
| `5432` portu kullanımda hatası | Bu projede zaten `5434` kullanılır. Başka bir portu seçtiyseniz `appsettings.json`'ı güncelleyin |
| Şifreyi unuttum | Tek komutla kullanıcıları sıfırlayın, uygulamayı yeniden açınca `admin` / `admin123` yeniden oluşur: `docker exec sentinel-postgres psql -U sentinel -d sentinel_asset -c 'UPDATE "Assignments" SET "AssignedByUserId" = NULL, "ReturnedByUserId" = NULL; UPDATE "MaintenanceRecords" SET "CreatedByUserId" = NULL, "CompletedByUserId" = NULL; DELETE FROM "Users";'` (Eski kayıtlar açılışta otomatik olarak yeni admin'e atanır.) |
| Sunum öncesi temiz başlangıç | **Ayarlar → Örnek Veriyi Sıfırla** |

## Kullanılan kütüphaneler

Avalonia UI, CommunityToolkit.Mvvm, Entity Framework Core, Npgsql, QuestPDF (PDF; Community lisansı), ClosedXML (Excel), QRCoder (QR kod).

## Gelecek geliştirmeler (v1.0 kapsamı dışında)

Ağ cihazı izleme sistemleriyle (Network Sentinel) birleştirme, e-posta / bildirim, rol bazlı yetkilendirme, kamerayla QR okuma.
