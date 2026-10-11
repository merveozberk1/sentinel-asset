using System;
using System.Collections.Generic;
using System.Linq;
using Avalonia.Media;
using Microsoft.EntityFrameworkCore;
using SentinelAsset.App.Data;
using SentinelAsset.App.Models;

namespace SentinelAsset.App.ViewModels;

// Üstteki sayı kartlarından biri
public record StatCard(string Label, int Value, IBrush Accent);

// "Son işlemler" listesindeki bir satır
public record ActivityItem(string Title, string Detail, DateTime Date)
{
    public string DateText => Date.ToString("dd.MM.yyyy");
}

public class DashboardViewModel : ViewModelBase
{
    public List<StatCard> Cards { get; }
    public List<ActivityItem> RecentActivities { get; }
    public bool HasNoActivity => RecentActivities.Count == 0;

    public DashboardViewModel()
    {
        using var db = new AppDbContext();

        // --- Sayı kartları ---
        // SQL karşılığı: SELECT "Status", COUNT(*) FROM "Equipment" GROUP BY "Status"
        var countsByStatus = db.Equipment
            .GroupBy(e => e.Status)
            .Select(g => new { Status = g.Key, Count = g.Count() })
            .ToDictionary(x => x.Status, x => x.Count);

        // SQL karşılığı: SELECT COUNT(*) FROM "Equipment"
        int total = db.Equipment.Count();

        Cards = new List<StatCard>
        {
            new("Toplam Ekipman", total,                                   Brush.Parse("#64748B")),
            new("Zimmetli",       countsByStatus.GetValueOrDefault(EquipmentStatus.Zimmetli), Brush.Parse("#2563EB")),
            new("Depoda",         countsByStatus.GetValueOrDefault(EquipmentStatus.Depoda),   Brush.Parse("#16A34A")),
            new("Bakımda",        countsByStatus.GetValueOrDefault(EquipmentStatus.Bakimda),  Brush.Parse("#D97706")),
            new("Arızalı",        countsByStatus.GetValueOrDefault(EquipmentStatus.Arizali),  Brush.Parse("#DC2626")),
        };

        // --- Son işlemler ---
        var activities = new List<ActivityItem>();

        // Son zimmetlemeler (Assignments + Equipment + Personnel tablolarının JOIN'i)
        var assigned = db.Assignments
            .Include(a => a.Equipment).Include(a => a.Personnel).Include(a => a.AssignedBy)
            .OrderByDescending(a => a.AssignedDate).Take(10).ToList();
        foreach (var a in assigned)
            activities.Add(new ActivityItem("Ekipman zimmetlendi",
                $"{EquipmentText(a.Equipment)} → {PersonText(a.Personnel)}{ByText(a.AssignedBy)}", a.AssignedDate));

        // Son iadeler
        var returned = db.Assignments
            .Include(a => a.Equipment).Include(a => a.Personnel).Include(a => a.ReturnedBy)
            .Where(a => a.ReturnDate != null)
            .OrderByDescending(a => a.ReturnDate).Take(10).ToList();
        foreach (var a in returned)
            activities.Add(new ActivityItem("Ekipman iade edildi",
                $"{EquipmentText(a.Equipment)} ← {PersonText(a.Personnel)}{ByText(a.ReturnedBy)}", a.ReturnDate!.Value));

        // Son bakım/arıza kayıtları
        var records = db.MaintenanceRecords
            .Include(m => m.Equipment).Include(m => m.CreatedBy)
            .OrderByDescending(m => m.RecordDate).Take(10).ToList();
        foreach (var m in records)
        {
            string title = m.Type == MaintenanceType.Ariza ? "Arıza kaydı oluşturuldu" : "Ekipman bakıma gönderildi";
            activities.Add(new ActivityItem(title, $"{EquipmentText(m.Equipment)} · {m.Description}{ByText(m.CreatedBy)}", m.RecordDate));
        }

        // Tamamlanan bakımlar
        var completed = db.MaintenanceRecords
            .Include(m => m.Equipment).Include(m => m.CompletedBy)
            .Where(m => m.CompletedDate != null)
            .OrderByDescending(m => m.CompletedDate).Take(10).ToList();
        foreach (var m in completed)
            activities.Add(new ActivityItem("Bakım tamamlandı",
                $"{EquipmentText(m.Equipment)} · {m.Description}{ByText(m.CompletedBy)}", m.CompletedDate!.Value));

        // Hepsini tarihe göre sıralayıp en yeni 8 tanesini göster
        RecentActivities = activities.OrderByDescending(x => x.Date).Take(8).ToList();
    }

    private static string EquipmentText(Equipment? e) => e == null ? "-" : $"{e.Code} · {e.Name}";
    // " · Sistem Yöneticisi" gibi: işlemi yapan kullanıcı (eski kayıtta yoksa boş)
    private static string ByText(User? u) => u == null ? "" : $" · {u.FullName}";
    private static string PersonText(Personnel? p) => p == null ? "-" : $"{p.FirstName} {p.LastName}";
}
