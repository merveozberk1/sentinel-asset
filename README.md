# Sentinel Asset

[![Testler](https://github.com/merveozberk1/sentinel-asset/actions/workflows/tests.yml/badge.svg)](https://github.com/merveozberk1/sentinel-asset/actions/workflows/tests.yml)

**Türkçe** | [English](README.en.md)

Teknik ekipman ve zimmet yönetimi için masaüstü otomasyonu. Kurumdaki ekipmanların envanterini, kimde olduğunu,
zimmet / iade geçmişini ve bakım / arıza kayıtlarını takip eder.

> Ders projesi. C# + Avalonia UI + Entity Framework Core + PostgreSQL. macOS, Windows ve Linux'ta çalışır.

## Özellikler

- **Giriş:** Kullanıcı adı ve şifre (şifreler PBKDF2 ile hash'lenir), hatalı deneme sınırı, şifre değiştirme, ilk açılışta yönetici hesabı kurulumu
- **Dashboard:** Toplam / zimmetli / depoda / bakımda / arızalı ekipman sayıları ve son işlemler (kimin yaptığıyla)
- **Ekipmanlar:** Ekleme, düzenleme, silme, arama, kategori ve durum filtresi, **QR kod** üretme (PNG olarak kaydetme)
- **Ekipman kartı:** Tek ekranda durum, kimde olduğu, tüm zimmet geçmişi, bakım geçmişi ve hızlı zimmet / iade. "Kod ile bul" kutusuna ekipman kodunu yazıp Enter'a basmak (veya QR okuyucuyla okutmak) kartı açar
- **Personeller:** Ekleme, düzenleme, silme, arama; T.C. kimlik no (algoritmayla doğrulanır) veya pasaport no; ülke koduyla telefon doğrulama; detay sayfasında üzerindeki ekipmanlar ve geçmiş
- **Zimmet işlemleri:** Zimmetleme ve iade, geçmiş korunur (kayıt silinmez); **Zimmet Tutanağı (PDF)** imza alanlarıyla
- **Bakım / arıza:** Kayıt açma, bakıma alma, tamamlama; ekipman durumu otomatik güncellenir
- **Raporlar:** Doğrudan SQL sorgularıyla üretilen 5 rapor (sorgu ekranda görülebilir); **Excel** ve **PDF** olarak aktarma
- **Ayarlar:** Şifre değiştirme, kategori yönetimi, sistem bilgisi, örnek veriyi sıfırlama

## İş kuralları (C# tarafında denetlenir)

- Bir ekipman aynı anda yalnızca bir personele zimmetlenebilir. Kural hem C# kodunda hem veritabanında (kısmi benzersiz indeks) korunur.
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

**1. PostgreSQL'i Docker'da başlat** (tek satır). `<guclu-bir-sifre>` yerine kendi belirlediğiniz bir şifreyi yazın:

```bash
docker run -d --name sentinel-postgres --restart unless-stopped -e POSTGRES_USER=sentinel -e POSTGRES_PASSWORD=<guclu-bir-sifre> -e POSTGRES_DB=sentinel_asset -p 127.0.0.1:5434:5432 -v sentinel_pgdata:/var/lib/postgresql/data postgres:16
```

> - `127.0.0.1:5434:5432`: veritabanı **sadece bu bilgisayardan** erişilebilir (aynı ağdaki başkaları bağlanamaz).
> - Port olarak `5434` seçildi, çünkü makinede başka bir PostgreSQL 5432'yi kullanıyor olabilir.
> - `--restart unless-stopped`: Docker açılınca container da kendiliğinden başlar.

**2. Projeyi indir ve veritabanı ayarını oluştur:**

```bash
git clone https://github.com/merveozberk1/sentinel-asset.git
cd sentinel-asset
cp SentinelAsset.App/appsettings.example.json SentinelAsset.App/appsettings.json
```

`SentinelAsset.App/appsettings.json` dosyasını açıp `Password=` kısmına 1. adımda belirlediğiniz şifreyi yazın.
Bu dosya **git'e gönderilmez** (`.gitignore`'dadır), şifreniz depoya girmez.

**3. Çalıştır:**

```bash
dotnet run --project SentinelAsset.App
```

İlk çalıştırmada uygulama tabloları kendisi oluşturur ve örnek veriyi (30 ekipman, 8 personel, zimmet ve bakım kayıtları) yükler.

**4. İlk kurulum ekranı:** Sistemde hiç kullanıcı yoksa uygulama **"İlk Kurulum"** ekranını açar. Yönetici adını ve **kendi şifrenizi (en az 8 karakter)** belirlersiniz.
Kodda hiçbir varsayılan kullanıcı veya şifre yoktur. Sonra bu bilgilerle giriş yaparsınız.

## Ayarlar

Veritabanı bağlantısı `SentinelAsset.App/appsettings.json` dosyasındadır (örnek: [`appsettings.example.json`](SentinelAsset.App/appsettings.example.json)):

```json
{
  "ConnectionStrings": {
    "Default": "Host=localhost;Port=5434;Database=sentinel_asset;Username=sentinel;Password=BURAYA_VERITABANI_SIFRENIZI_YAZIN"
  }
}
```

Dosyaya dokunmadan değiştirmek için `SENTINEL_DB` ortam değişkeni de kullanılabilir (dosyadan önceliklidir):

```bash
SENTINEL_DB="Host=...;Port=...;Database=...;Username=...;Password=..." dotnet run --project SentinelAsset.App
```

Veritabanına ulaşılamazsa uygulama çökmez; "Veritabanına bağlanılamadı" ekranı ve **Tekrar Dene** butonu gösterilir.

## Güvenlik

| Konu | Nasıl |
|---|---|
| Veritabanı şifresi | Kodda yok. `appsettings.json` içinde durur, bu dosya `.gitignore`'dadır ve GitHub'a gönderilmez |
| Veritabanı erişimi | Docker portu yalnızca `127.0.0.1`'e bağlıdır, ağdan erişilemez |
| Yönetici şifresi | Kodda varsayılan şifre yok; ilk kurulumda kullanıcı belirler (en az 8 karakter) |
| Şifre saklama | PBKDF2-SHA256, 600.000 tekrar, her şifre için rastgele tuz. Eski hash'ler girişte otomatik güncellenir |
| Kaba kuvvet koruması | 5 hatalı denemeden sonra giriş 30 saniye kilitlenir; kullanıcı adı var/yok bilgisi süreden anlaşılmaz |
| SQL enjeksiyonu | Kullanıcı girdisi her zaman parametreli EF Core sorgularıyla işlenir; ham SQL yalnızca sabit raporlarda kullanılır |
| Silmeye karşı koruma | Geçmişi olan kayıtlar silinemez (foreign key `RESTRICT`) |

Veritabanı şifresini yenilemek için (şifre ekrana yazdırılmaz, `appsettings.json` otomatik güncellenir):

```bash
./scripts/rotate-db-password.sh
```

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
SentinelAsset.Tests/   Otomatik testler (xUnit)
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

## Testler

59 otomatik test (xUnit): zimmet / iade kuralları, bakım yaşam döngüsü, veritabanı kısıtları (foreign key, benzersizlik),
veri tutarlılığı, giriş güvenliği (hash yenileme, deneme sınırı, ilk kurulum), T.C. kimlik / telefon / pasaport doğrulama, metin düzenleme, QR üretimi.

```bash
dotnet test
```

Testler gerçek verinize dokunmaz: `appsettings.json`'daki bağlantıyı kullanıp **ayrı bir `sentinel_test` veritabanı** oluşturur ve her çalıştırmada
sıfırdan kurar (test veritabanı adı `_test` ile bitmiyorsa güvenlik için testler durur). Başka bir bağlantı için `SENTINEL_TEST_DB` ortam değişkeni kullanılabilir.
PostgreSQL container'ı çalışıyor ve `appsettings.json` hazır olmalıdır.

Testler her gönderimde GitHub Actions üzerinde, geçici bir PostgreSQL ile otomatik çalışır ([`tests.yml`](.github/workflows/tests.yml)).

## Sorun giderme

| Sorun | Çözüm |
|---|---|
| "Veritabanına bağlanılamadı" ekranı | Docker Desktop'ı açın, `docker ps` ile `sentinel-postgres`'in çalıştığını kontrol edin, gerekirse `docker start sentinel-postgres` |
| Port kullanımda hatası | Bu projede `5434` kullanılır. Başka bir portu seçtiyseniz `appsettings.json`'daki portu da güncelleyin |
| Yönetici şifresini unuttum | Kullanıcıları sıfırlayın, uygulamayı yeniden açınca **İlk Kurulum** ekranı çıkar ve yeni şifre belirlersiniz: `docker exec sentinel-postgres psql -U sentinel -d sentinel_asset -c 'UPDATE "Assignments" SET "AssignedByUserId" = NULL, "ReturnedByUserId" = NULL; UPDATE "MaintenanceRecords" SET "CreatedByUserId" = NULL, "CompletedByUserId" = NULL; DELETE FROM "Users";'` (Eski kayıtlar yeni yöneticiye otomatik atanır.) |
| "Veritabanı bağlantı ayarı bulunamadı" | `cp SentinelAsset.App/appsettings.example.json SentinelAsset.App/appsettings.json` yapıp şifreyi yazın |
| Sunum öncesi temiz başlangıç | **Ayarlar → Örnek Veriyi Sıfırla** |

## Ekran görüntüleri

Ekran görüntüleri tanıtım deposunda: [sentinel-asset-showcase](https://github.com/merveozberk1/sentinel-asset-showcase)

## Kullanılan kütüphaneler

Avalonia UI, CommunityToolkit.Mvvm, Entity Framework Core, Npgsql, QuestPDF (PDF; Community lisansı), ClosedXML (Excel), QRCoder (QR kod).

## Gelecek geliştirmeler (v1.0 kapsamı dışında)

Ağ cihazı izleme sistemleriyle (Network Sentinel) birleştirme, e-posta / bildirim, rol bazlı yetkilendirme, kamerayla QR okuma.
