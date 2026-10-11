-- ============================================================================
--  SENTINEL ASSET  -  Örnek SQL Sorguları
--  Veritabanı: PostgreSQL 16   |   Veritabanı adı: sentinel_asset
--
--  Çalıştırma (Docker):
--    docker exec -i sentinel-postgres psql -U sentinel -d sentinel_asset < sql/02_sorgular.sql
--
--  Tek bir sorguyu denemek için:
--    docker exec -it sentinel-postgres psql -U sentinel -d sentinel_asset
--
--  NOT: Veriyi değiştiren sorgular (INSERT / UPDATE / DELETE) BEGIN ... ROLLBACK
--  içindedir. Dosyayı çalıştırmak veritabanındaki verileri kalıcı olarak değiştirmez.
--
--  Tablo ve sütun adları büyük harf içerdiği için çift tırnak ("...") kullanılır.
--  Durumlar yazı olarak saklanır:
--    Equipment.Status          : Depoda | Zimmetli | Bakimda | Arizali
--    MaintenanceRecords.Type   : Bakim | Ariza
--    MaintenanceRecords.Status : Acik | Bakimda | Tamamlandi
-- ============================================================================


-- ############################################################################
--  BÖLÜM 1 - SELECT, WHERE, ORDER BY
-- ############################################################################

-- 1.1  Tüm ekipman kategorileri (SELECT + ORDER BY)
SELECT "Id", "Name"
FROM "EquipmentCategories"
ORDER BY "Name";

-- 1.2  Depodaki ekipmanlar (WHERE)
SELECT "Code", "Name", "Brand", "Model", "SerialNumber"
FROM "Equipment"
WHERE "Status" = 'Depoda'
ORDER BY "Code";

-- 1.3  Kritiklik seviyesi yüksek VE zimmetli ekipmanlar (WHERE + AND)
SELECT "Code", "Name", "Criticality", "Status"
FROM "Equipment"
WHERE "Criticality" = 'Yuksek' AND "Status" = 'Zimmetli'
ORDER BY "Code";

-- 1.4  Arama: kod, ad, marka, model veya seri no içinde "dell" geçenler (ILIKE = büyük/küçük harf duyarsız)
SELECT "Code", "Name", "Brand", "Model"
FROM "Equipment"
WHERE "Code"  ILIKE '%dell%'
   OR "Name"  ILIKE '%dell%'
   OR "Brand" ILIKE '%dell%'
   OR "Model" ILIKE '%dell%'
   OR "SerialNumber" ILIKE '%dell%'
ORDER BY "Code";

-- 1.5  Sisteme en son eklenen 5 ekipman (ORDER BY ... DESC + LIMIT)
SELECT "Code", "Name", "CreatedAt"
FROM "Equipment"
ORDER BY "CreatedAt" DESC, "Id" DESC
LIMIT 5;


-- ############################################################################
--  BÖLÜM 2 - JOIN
-- ############################################################################

-- 2.1  Ekipman + kategorisi (INNER JOIN, 2 tablo)
SELECT e."Code", e."Name", c."Name" AS "Kategori"
FROM "Equipment" e
JOIN "EquipmentCategories" c ON c."Id" = e."CategoryId"
ORDER BY c."Name", e."Code";

-- 2.2  Şu an hangi ekipman kimde? (3 tablo JOIN: Assignments + Equipment + Personnel)
--      ReturnDate boş (NULL) olan zimmet = hâlâ personelin üzerinde
SELECT e."Code",
       e."Name"  AS "Ekipman",
       p."FirstName" || ' ' || p."LastName" AS "Personel",
       a."AssignedDate"::date AS "Zimmet Tarihi"
FROM "Assignments" a
JOIN "Equipment" e ON e."Id" = a."EquipmentId"
JOIN "Personnel" p ON p."Id" = a."PersonnelId"
WHERE a."ReturnDate" IS NULL
ORDER BY e."Code";

-- 2.3  Bir personelin üzerindeki ekipmanlar (sicil no: P-003)
SELECT p."FirstName" || ' ' || p."LastName" AS "Personel",
       e."Code", e."Name", c."Name" AS "Kategori"
FROM "Personnel" p
JOIN "Assignments" a ON a."PersonnelId" = p."Id" AND a."ReturnDate" IS NULL
JOIN "Equipment" e   ON e."Id" = a."EquipmentId"
JOIN "EquipmentCategories" c ON c."Id" = e."CategoryId"
WHERE p."RegistrationNo" = 'P-003'
ORDER BY e."Code";

-- 2.4  Bir ekipmanın tüm zimmet geçmişi: "Bu ekipman daha önce kimlerde kullanılmış?" (EQ-0027)
--      Kayıtlar silinmez, iade edilince sadece ReturnDate dolar.
SELECT e."Code",
       p."FirstName" || ' ' || p."LastName" AS "Personel",
       a."AssignedDate"::date AS "Zimmet Tarihi",
       COALESCE(a."ReturnDate"::text, 'Devam ediyor') AS "İade Tarihi"
FROM "Assignments" a
JOIN "Equipment" e ON e."Id" = a."EquipmentId"
JOIN "Personnel" p ON p."Id" = a."PersonnelId"
WHERE e."Code" = 'EQ-0027'
ORDER BY a."AssignedDate" DESC;

-- 2.5  Bir ekipmanın bakım / arıza geçmişi (EQ-0027)
SELECT e."Code", m."Type" AS "Tür", m."Description" AS "Açıklama",
       m."RecordDate"::date AS "Kayıt", m."CompletedDate"::date AS "Tamamlanma", m."Status" AS "Durum"
FROM "MaintenanceRecords" m
JOIN "Equipment" e ON e."Id" = m."EquipmentId"
WHERE e."Code" = 'EQ-0027'
ORDER BY m."RecordDate" DESC;

-- 2.6  Şu an bakımda veya arızalı olan ekipmanlar (tamamlanmamış kayıtlar)
SELECT e."Code", e."Name", e."Status" AS "Ekipman Durumu",
       m."Type" AS "Tür", m."Description" AS "Açıklama", m."RecordDate"::date AS "Tarih"
FROM "MaintenanceRecords" m
JOIN "Equipment" e ON e."Id" = m."EquipmentId"
WHERE m."Status" <> 'Tamamlandi'
ORDER BY m."RecordDate" DESC;

-- 2.7  Kim hangi işlemi yaptı? Son 10 zimmet işlemi (Assignments + Users JOIN)
SELECT a."AssignedDate"::date AS "Tarih",
       e."Code",
       p."FirstName" || ' ' || p."LastName" AS "Personel",
       u."FullName" AS "Zimmeti Veren Kullanıcı"
FROM "Assignments" a
JOIN "Equipment" e ON e."Id" = a."EquipmentId"
JOIN "Personnel" p ON p."Id" = a."PersonnelId"
LEFT JOIN "Users" u ON u."Id" = a."AssignedByUserId"
ORDER BY a."AssignedDate" DESC, a."Id" DESC
LIMIT 10;


-- ############################################################################
--  BÖLÜM 3 - COUNT, GROUP BY, HAVING (Dashboard ve Raporlar bu sorgularla çalışır)
-- ############################################################################

-- 3.1  Toplam ekipman sayısı (COUNT)
SELECT COUNT(*) AS "Toplam Ekipman"
FROM "Equipment";

-- 3.2  Duruma göre ekipman sayısı (GROUP BY + COUNT)  ->  Dashboard kartları
SELECT "Status" AS "Durum", COUNT(*) AS "Adet"
FROM "Equipment"
GROUP BY "Status"
ORDER BY "Adet" DESC;

-- 3.3  Kategoriye göre ekipman sayısı (LEFT JOIN: ekipmanı olmayan kategoriler de 0 ile görünür)
SELECT c."Name" AS "Kategori", COUNT(e."Id") AS "Adet"
FROM "EquipmentCategories" c
LEFT JOIN "Equipment" e ON e."CategoryId" = c."Id"
GROUP BY c."Name"
ORDER BY "Adet" DESC, c."Name";

-- 3.4  Personel başına zimmetli ekipman sayısı (LEFT JOIN + GROUP BY)
--      Koşul JOIN içinde (ON ... AND ReturnDate IS NULL), böylece ekipmanı olmayan personel de 0 ile listelenir.
SELECT p."RegistrationNo", p."FirstName" || ' ' || p."LastName" AS "Personel",
       COUNT(a."Id") AS "Ekipman Sayısı"
FROM "Personnel" p
LEFT JOIN "Assignments" a ON a."PersonnelId" = p."Id" AND a."ReturnDate" IS NULL
GROUP BY p."Id", p."RegistrationNo", p."FirstName", p."LastName"
ORDER BY "Ekipman Sayısı" DESC, p."RegistrationNo";

-- 3.5  Birden fazla kez zimmetlenmiş ekipmanlar (GROUP BY + HAVING)
--      WHERE satırları filtreler, HAVING gruplanmış sonucu filtreler.
SELECT e."Code", e."Name", COUNT(a."Id") AS "Zimmet Sayısı"
FROM "Equipment" e
JOIN "Assignments" a ON a."EquipmentId" = e."Id"
GROUP BY e."Id", e."Code", e."Name"
HAVING COUNT(a."Id") > 1
ORDER BY "Zimmet Sayısı" DESC, e."Code";

-- 3.6  İade edilmiş zimmetlerde ortalama / en kısa / en uzun kullanım süresi (gün) (AVG, MIN, MAX)
SELECT ROUND(AVG(EXTRACT(DAY FROM a."ReturnDate" - a."AssignedDate")), 1) AS "Ortalama Gün",
       MIN(EXTRACT(DAY FROM a."ReturnDate" - a."AssignedDate")) AS "En Kısa",
       MAX(EXTRACT(DAY FROM a."ReturnDate" - a."AssignedDate")) AS "En Uzun"
FROM "Assignments" a
WHERE a."ReturnDate" IS NOT NULL;

-- 3.7  Birimlere (departman) göre zimmetli ekipman sayısı (JOIN + GROUP BY)
SELECT p."Department" AS "Birim", COUNT(a."Id") AS "Zimmetli Ekipman"
FROM "Personnel" p
JOIN "Assignments" a ON a."PersonnelId" = p."Id" AND a."ReturnDate" IS NULL
GROUP BY p."Department"
ORDER BY "Zimmetli Ekipman" DESC, p."Department";


-- ############################################################################
--  BÖLÜM 4 - ALT SORGU
-- ############################################################################

-- 4.1  Hiç zimmetlenmemiş ekipmanlar (NOT EXISTS alt sorgusu)
SELECT e."Code", e."Name", e."Status"
FROM "Equipment" e
WHERE NOT EXISTS (SELECT 1 FROM "Assignments" a WHERE a."EquipmentId" = e."Id")
ORDER BY e."Code";

-- 4.2  Üzerinde en az bir ekipman bulunan personeller (IN alt sorgusu)
SELECT "RegistrationNo", "FirstName", "LastName", "Department"
FROM "Personnel"
WHERE "Id" IN (SELECT "PersonnelId" FROM "Assignments" WHERE "ReturnDate" IS NULL)
ORDER BY "RegistrationNo";

-- 4.3  Tutarlılık kontrolü: durumu "Zimmetli" olduğu halde açık zimmet kaydı olmayan ekipman var mı?
--      (Sonuç boş olmalı. Sistem durum ile zimmet kaydını birlikte günceller.)
SELECT e."Code", e."Status"
FROM "Equipment" e
WHERE e."Status" = 'Zimmetli'
  AND NOT EXISTS (SELECT 1 FROM "Assignments" a WHERE a."EquipmentId" = e."Id" AND a."ReturnDate" IS NULL);


-- ############################################################################
--  BÖLÜM 5 - INSERT, UPDATE, DELETE
--  Hepsi BEGIN ... ROLLBACK içindedir: sonuçlar gösterilir ama kalıcı olmaz.
--  (Kalıcı yapmak için ROLLBACK yerine COMMIT yazın.)
-- ############################################################################

-- 5.1  INSERT: yeni kategori ekle
BEGIN;
INSERT INTO "EquipmentCategories" ("Name")
VALUES ('Sunucu Odası')
RETURNING "Id", "Name";
ROLLBACK;

-- 5.2  UPDATE: bir ekipmanın durumunu değiştir
BEGIN;
UPDATE "Equipment"
SET "Status" = 'Bakimda'
WHERE "Code" = 'EQ-0020'
RETURNING "Code", "Status";
ROLLBACK;

-- 5.3  DELETE: bir kategori ekle ve sil (ekipmanı olmayan kategori silinebilir)
BEGIN;
INSERT INTO "EquipmentCategories" ("Name") VALUES ('Geçici Kategori');
DELETE FROM "EquipmentCategories" WHERE "Name" = 'Geçici Kategori'
RETURNING "Name";
ROLLBACK;

-- NOT: Zimmet geçmişi olan bir ekipmanı silmeye çalışırsanız veritabanı izin vermez:
--   DELETE FROM "Equipment" WHERE "Code" = 'EQ-0001';
--   ERROR: update or delete on table "Equipment" violates foreign key constraint
--          "FK_Assignments_Equipment_EquipmentId" on table "Assignments"
-- Çünkü ilişkiler ON DELETE RESTRICT ile kurulmuştur: geçmiş kayıtlar korunur.

-- NOT: Aynı ekipmana ikinci bir AÇIK (iade edilmemiş) zimmet eklenemez, bunu veritabanı da garanti eder.
--   Örnek: EQ-0001 şu an zimmetliyse aşağıdaki ekleme hata verir:
--   INSERT INTO "Assignments" ("EquipmentId", "PersonnelId", "AssignedDate")
--   SELECT "Id", 5, CURRENT_DATE FROM "Equipment" WHERE "Code" = 'EQ-0001';
--   ERROR: duplicate key value violates unique constraint "UX_Assignments_OneOpenPerEquipment"
-- Bu kısmi benzersiz indekstir: sadece "ReturnDate IS NULL" olan satırlar arasında EquipmentId tekrar edemez.
-- (İade edilmiş eski kayıtlar sınırsızdır, böylece zimmet geçmişi birikebilir.)


-- ############################################################################
--  BÖLÜM 6 - TRANSACTION (zimmetleme işlemi)
--  Uygulamadaki "Zimmetle" butonu bu iki adımı TEK işlemde yapar:
--    1) Assignments tablosuna yeni zimmet kaydı ekle
--    2) Equipment tablosunda durumu "Zimmetli" yap
--  Biri başarısız olursa diğeri de geri alınır (ya ikisi birden olur ya hiçbiri).
-- ############################################################################

BEGIN;

INSERT INTO "Assignments" ("EquipmentId", "PersonnelId", "AssignedDate", "Note", "AssignedByUserId")
SELECT e."Id", p."Id", CURRENT_DATE, 'SQL ile örnek zimmet', (SELECT MIN("Id") FROM "Users")
FROM "Equipment" e, "Personnel" p
WHERE e."Code" = 'EQ-0020' AND p."RegistrationNo" = 'P-001';

UPDATE "Equipment" SET "Status" = 'Zimmetli' WHERE "Code" = 'EQ-0020';

-- İşlemin ortasında sonucu görelim:
SELECT e."Code", e."Status", p."FirstName" || ' ' || p."LastName" AS "Personel", a."ReturnDate"
FROM "Assignments" a
JOIN "Equipment" e ON e."Id" = a."EquipmentId"
JOIN "Personnel" p ON p."Id" = a."PersonnelId"
WHERE e."Code" = 'EQ-0020' AND a."ReturnDate" IS NULL;

ROLLBACK;   -- Geri al: veritabanı eski hâline döner
