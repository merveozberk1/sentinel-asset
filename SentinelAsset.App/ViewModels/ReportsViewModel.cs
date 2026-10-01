using System;
using System.Collections.Generic;
using System.Linq;
using CommunityToolkit.Mvvm.ComponentModel;
using Microsoft.EntityFrameworkCore;
using SentinelAsset.App.Data;
using SentinelAsset.App.Models;

namespace SentinelAsset.App.ViewModels;

// SQL sorgusundan dönen "etiket + sayı" satırı. Sütun adları SQL'deki takma adlarla (AS) aynı olmalı.
public class ReportItem
{
    public string Label { get; set; } = "";
    public int Value { get; set; }
}

// Bakım/arıza raporu için SQL'den dönen satır
public class FaultItem
{
    public string Code { get; set; } = "";
    public string Name { get; set; } = "";
    public string EquipmentStatus { get; set; } = "";
    public string RecordType { get; set; } = "";
    public string RecordStatus { get; set; } = "";
    public string Description { get; set; } = "";
    public DateTime RecordDate { get; set; }
}

// Ekranda gösterilecek bakım/arıza satırı
public record FaultRow(string Code, string Name, string EquipmentStatus, string RecordType, string Description, string DateText);

// İki sütunlu (etiket / sayı) bir rapor kartı
public record ReportSection(string Title, string Description, string LabelHeader, string ValueHeader, string Sql, List<ReportItem> Rows)
{
    public bool IsEmpty => Rows.Count == 0;
}

public partial class ReportsViewModel : ViewModelBase
{
    // Excel/PDF aktarma sonucu mesajları
    [ObservableProperty] public partial string ExportSuccess { get; set; } = "";
    [ObservableProperty] public partial string ExportError { get; set; } = "";

    // ---------------- SQL SORGULARI ----------------
    // Bu metinler hem veritabanında çalıştırılır hem de ekranda gösterilir.

    private const string StatusSql = """
        SELECT "Status" AS "Label", COUNT(*)::int AS "Value"
        FROM "Equipment"
        GROUP BY "Status"
        ORDER BY "Value" DESC
        """;

    private const string CategorySql = """
        SELECT c."Name" AS "Label", COUNT(e."Id")::int AS "Value"
        FROM "EquipmentCategories" c
        LEFT JOIN "Equipment" e ON e."CategoryId" = c."Id"
        GROUP BY c."Name"
        ORDER BY "Value" DESC, c."Name"
        """;

    private const string PerPersonSql = """
        SELECT p."RegistrationNo" || ' · ' || p."FirstName" || ' ' || p."LastName" AS "Label",
               COUNT(a."Id")::int AS "Value"
        FROM "Personnel" p
        LEFT JOIN "Assignments" a ON a."PersonnelId" = p."Id" AND a."ReturnDate" IS NULL
        GROUP BY p."Id", p."RegistrationNo", p."FirstName", p."LastName"
        ORDER BY "Value" DESC, p."RegistrationNo"
        """;

    private const string MultiUserSql = """
        SELECT e."Code" || ' · ' || e."Name" AS "Label", COUNT(a."Id")::int AS "Value"
        FROM "Equipment" e
        JOIN "Assignments" a ON a."EquipmentId" = e."Id"
        GROUP BY e."Id", e."Code", e."Name"
        HAVING COUNT(a."Id") > 1
        ORDER BY "Value" DESC, e."Code"
        """;

    public const string FaultSql = """
        SELECT e."Code", e."Name", e."Status" AS "EquipmentStatus",
               m."Type" AS "RecordType", m."Status" AS "RecordStatus",
               m."Description", m."RecordDate"
        FROM "MaintenanceRecords" m
        JOIN "Equipment" e ON e."Id" = m."EquipmentId"
        WHERE m."Status" <> 'Tamamlandi'
        ORDER BY m."RecordDate" DESC, e."Code"
        """;

    // ---------------- EKRANDA GÖSTERİLENLER ----------------
    public List<ReportSection> Sections { get; }
    public List<FaultRow> FaultRows { get; }
    public string FaultTitle => $"Bakımda ve arızalı ekipmanlar ({FaultRows.Count})";
    public bool HasNoFault => FaultRows.Count == 0;

    public ReportsViewModel()
    {
        using var db = new AppDbContext();

        // Raw SQL: Veritabanına SQL metnini olduğu gibi gönderir, sonucu ReportItem listesine çevirir.
        var byStatus = db.Database.SqlQueryRaw<ReportItem>(StatusSql).ToList();

        // Veritabanındaki "Bakimda" gibi değerleri ekranda "Bakımda" olarak göster
        foreach (var item in byStatus)
            if (Enum.TryParse<EquipmentStatus>(item.Label, out var s))
                item.Label = EnumText.Of(s);

        Sections = new List<ReportSection>
        {
            new("Duruma göre ekipman sayısı",
                "Envanterdeki ekipmanlar durumlarına göre gruplanır.",
                "Durum", "Adet", StatusSql, byStatus),

            new("Kategoriye göre ekipman sayısı",
                "Ekipmanı olmayan kategoriler de 0 ile listelenir (LEFT JOIN).",
                "Kategori", "Adet", CategorySql,
                db.Database.SqlQueryRaw<ReportItem>(CategorySql).ToList()),

            new("Personel başına zimmetli ekipman",
                "Sadece iade edilmemiş zimmetler sayılır. Hiç ekipmanı olmayan personel 0 görünür.",
                "Personel", "Ekipman", PerPersonSql,
                db.Database.SqlQueryRaw<ReportItem>(PerPersonSql).ToList()),

            new("Birden fazla kişide kullanılmış ekipmanlar",
                "Zimmet geçmişinde 2 veya daha fazla kayıt olan ekipmanlar (HAVING).",
                "Ekipman", "Zimmet sayısı", MultiUserSql,
                db.Database.SqlQueryRaw<ReportItem>(MultiUserSql).ToList()),
        };

        FaultRows = db.Database.SqlQueryRaw<FaultItem>(FaultSql).ToList()
            .Select(f => new FaultRow(
                f.Code, f.Name,
                Enum.TryParse<EquipmentStatus>(f.EquipmentStatus, out var es) ? EnumText.Of(es) : f.EquipmentStatus,
                Enum.TryParse<MaintenanceType>(f.RecordType, out var mt) ? EnumText.Of(mt) : f.RecordType,
                f.Description,
                f.RecordDate.ToString("dd.MM.yyyy")))
            .ToList();
    }
}
