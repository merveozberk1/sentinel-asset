# SQL Dosyaları

| Dosya | İçerik |
|---|---|
| `01_tablolar.sql` | Tüm tabloları, primary key, foreign key ve benzersizlik kurallarını oluşturan SQL. Entity Framework migration'larından üretilmiştir. |
| `02_sorgular.sql` | Sunumda kullanılabilecek örnek sorgular: SELECT, WHERE, ORDER BY, JOIN, GROUP BY, HAVING, COUNT/AVG, alt sorgu, INSERT, UPDATE, DELETE ve transaction. |

## Çalıştırma

PostgreSQL Docker container'ının adı `sentinel-postgres` olmalıdır.

```bash
# Örnek sorguların hepsini çalıştır (veriyi kalıcı olarak değiştirmez)
docker exec -i sentinel-postgres psql -U sentinel -d sentinel_asset < sql/02_sorgular.sql

# Etkileşimli SQL konsolu aç
docker exec -it sentinel-postgres psql -U sentinel -d sentinel_asset
```

Konsolda yararlı komutlar: `\dt` (tabloları listele), `\d "Assignments"` (tablo yapısını göster), `\q` (çık).

## Boş bir veritabanına elle kurulum (isteğe bağlı)

Uygulama ilk açılışta tabloları kendisi oluşturur. SQL ile elle kurmak isterseniz:

```bash
docker exec -i sentinel-postgres psql -U sentinel -d sentinel_asset < sql/01_tablolar.sql
```

Elle kurulumdan sonra uygulama başlangıç kullanıcısını ve örnek veriyi kendisi ekler.
