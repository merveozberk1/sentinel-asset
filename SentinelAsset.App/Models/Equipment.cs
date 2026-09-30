using System;
using System.Collections.Generic;

namespace SentinelAsset.App.Models;

// Envanterdeki bir teknik ekipman (Equipment tablosu)
public class Equipment
{
    public int Id { get; set; }
    public string Code { get; set; } = "";            // Benzersiz kod: EQ-0027
    public string Name { get; set; } = "";
    public string? Brand { get; set; }
    public string? Model { get; set; }
    public string SerialNumber { get; set; } = "";
    public EquipmentStatus Status { get; set; } = EquipmentStatus.Depoda;
    public Criticality Criticality { get; set; } = Criticality.Orta;
    public DateTime CreatedAt { get; set; } = DateTime.Now;

    // Foreign key: bu ekipman hangi kategoride?
    public int CategoryId { get; set; }
    public EquipmentCategory? Category { get; set; }

    // Geçmiş kayıtlar
    public List<Assignment> Assignments { get; set; } = new();
    public List<MaintenanceRecord> MaintenanceRecords { get; set; } = new();
}
