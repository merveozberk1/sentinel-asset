using System;

namespace SentinelAsset.App.Models;

// Zimmet kaydı: hangi ekipman, hangi personele, ne zaman verildi/iade edildi (Assignments tablosu)
// İade edilince kayıt SİLİNMEZ, sadece ReturnDate doldurulur. Geçmiş böyle korunur.
public class Assignment
{
    public int Id { get; set; }

    public int EquipmentId { get; set; }
    public Equipment? Equipment { get; set; }

    public int PersonnelId { get; set; }
    public Personnel? Personnel { get; set; }

    public DateTime AssignedDate { get; set; }
    public DateTime? ReturnDate { get; set; }          // null = hâlâ zimmetli
    public string? Note { get; set; }

    // İşlemi yapan kullanıcılar (eski kayıtlarda boş olabilir)
    public int? AssignedByUserId { get; set; }
    public User? AssignedBy { get; set; }
    public int? ReturnedByUserId { get; set; }
    public User? ReturnedBy { get; set; }
}
