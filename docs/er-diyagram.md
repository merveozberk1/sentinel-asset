# Sentinel Asset - Veritabanı İlişki Şeması (ER Diyagramı)

Aşağıdaki diyagram GitHub'da otomatik çizilir. VS Code'da görmek için **Markdown Preview Mermaid Support**
eklentisini kurabilir veya https://mermaid.live adresine kodu yapıştırabilirsiniz.

```mermaid
erDiagram
    EquipmentCategories ||--o{ Equipment : "kategorisi"
    Equipment ||--o{ Assignments : "zimmet geçmişi"
    Personnel ||--o{ Assignments : "zimmetlenir"
    Equipment ||--o{ MaintenanceRecords : "bakım / arıza kaydı"
    Users |o--o{ Assignments : "zimmeti veren / iade alan"
    Users |o--o{ MaintenanceRecords : "kaydı açan / tamamlayan"

    Users {
        int Id PK
        string Username UK
        string PasswordHash
        string FullName
        bool IsActive
    }

    Personnel {
        int Id PK
        string RegistrationNo UK
        string FirstName
        string LastName
        string Department
        bool IsTurkishCitizen
        string IdentityNumber UK
        string PhoneCountryCode
        string Phone
        string Email
        bool IsActive
    }

    EquipmentCategories {
        int Id PK
        string Name UK
    }

    Equipment {
        int Id PK
        string Code UK
        string Name
        string Brand
        string Model
        string SerialNumber UK
        string Status
        string Criticality
        datetime CreatedAt
        int CategoryId FK
    }

    Assignments {
        int Id PK
        int EquipmentId FK
        int PersonnelId FK
        datetime AssignedDate
        datetime ReturnDate
        string Note
        int AssignedByUserId FK
        int ReturnedByUserId FK
    }

    MaintenanceRecords {
        int Id PK
        int EquipmentId FK
        string Type
        string Description
        datetime RecordDate
        string Status
        datetime CompletedDate
        int CreatedByUserId FK
        int CompletedByUserId FK
    }
```

## İlişkilerin anlamı

| İlişki | Anlamı |
|---|---|
| `EquipmentCategories` 1 → N `Equipment` | Bir kategoride birden çok ekipman olur. Ekipmanı olan kategori silinemez. |
| `Equipment` 1 → N `Assignments` | Bir ekipmanın zimmet **geçmişi** vardır. Aynı anda en fazla bir açık (ReturnDate boş) kaydı olur. |
| `Personnel` 1 → N `Assignments` | Bir personelin birden çok ekipmanı olabilir. |
| `Equipment` 1 → N `MaintenanceRecords` | Bir ekipmanın birden çok bakım / arıza kaydı olur. |
| `Users` 0..1 → N `Assignments` | Zimmeti veren (`AssignedByUserId`) ve iade alan (`ReturnedByUserId`) kullanıcı. Eski kayıtlarda boş olabilir. |
| `Users` 0..1 → N `MaintenanceRecords` | Kaydı açan (`CreatedByUserId`) ve tamamlayan (`CompletedByUserId`) kullanıcı. |

**Zincir:** `Personnel` → `Assignments` → `Equipment` → `MaintenanceRecords`

## Anahtar kavramlar

- **PK (Primary Key):** Her tablonun `Id` alanı, satırı benzersiz tanımlar.
- **FK (Foreign Key):** Başka tablonun satırına bağlanan alan (ör. `Assignments.EquipmentId` → `Equipment.Id`).
- **UK (Unique):** Tekrar edemeyen alan (ör. ekipman kodu, sicil no, seri no).
- **ON DELETE RESTRICT:** Bağlı kaydı olan bir satır silinemez. Bu sayede zimmet ve bakım **geçmişi kaybolmaz**.
- **Veritabanı seviyesinde tek açık zimmet:** `Assignments` tablosunda `UX_Assignments_OneOpenPerEquipment` adlı kısmi benzersiz indeks vardır (`EquipmentId` üzerinde, sadece `ReturnDate IS NULL` satırlar için). Aynı ekipman için ikinci bir açık zimmet kaydı veritabanı tarafından reddedilir. Bu, C# kodundaki kontrolün üstüne ikinci güvencedir.
- **Zimmet iadesi kaydı silmez:** İade edilince `Assignments.ReturnDate` dolar. `ReturnDate` boş olan kayıt = ekipman hâlâ personelin üzerinde.
- **Durumlar yazı olarak saklanır:** `Equipment.Status` (Depoda, Zimmetli, Bakimda, Arizali), `MaintenanceRecords.Type` (Bakim, Ariza), `MaintenanceRecords.Status` (Acik, Bakimda, Tamamlandi).

## Tabloları oluşturan SQL

Tüm `CREATE TABLE` ve `FOREIGN KEY` ifadeleri: [`sql/01_tablolar.sql`](../sql/01_tablolar.sql)
Örnek sorgular: [`sql/02_sorgular.sql`](../sql/02_sorgular.sql)
