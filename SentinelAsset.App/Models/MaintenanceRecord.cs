using System;

namespace SentinelAsset.App.Models;

// Bakım veya arıza kaydı (MaintenanceRecords tablosu)
public class MaintenanceRecord
{
    public int Id { get; set; }

    public int EquipmentId { get; set; }
    public Equipment? Equipment { get; set; }

    public MaintenanceType Type { get; set; }
    public string Description { get; set; } = "";
    public DateTime RecordDate { get; set; }
    public MaintenanceStatus Status { get; set; } = MaintenanceStatus.Acik;
    public DateTime? CompletedDate { get; set; }       // null = henüz tamamlanmadı

    // İşlemi yapan kullanıcılar (eski kayıtlarda boş olabilir)
    public int? CreatedByUserId { get; set; }
    public User? CreatedBy { get; set; }
    public int? CompletedByUserId { get; set; }
    public User? CompletedBy { get; set; }
}
