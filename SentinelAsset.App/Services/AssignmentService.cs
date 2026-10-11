using System;
using System.Linq;
using Microsoft.EntityFrameworkCore;
using SentinelAsset.App.Data;
using SentinelAsset.App.Models;

namespace SentinelAsset.App.Services;

// İşlem sonucu: başarılı mı, ekranda gösterilecek mesaj ne?
// IsDateError: hata tarihten kaynaklanıyorsa ekranda tarih seçimi açık kalsın diye kullanılır.
public record ServiceResult(bool Ok, string Message, bool IsDateError = false);

// Zimmetleme ve iade kuralları tek yerde durur. Hem "Zimmet İşlemleri" sayfası hem "Ekipman Kartı" bunu kullanır.
public static class AssignmentService
{
    public static ServiceResult Assign(int equipmentId, int personnelId, DateTime date, string? note)
    {
        date = date.Date;
        if (date > DateTime.Today)
            return new(false, "Zimmet tarihi gelecekte olamaz.", true);

        using var db = new AppDbContext();

        var equipment = db.Equipment.First(e => e.Id == equipmentId);
        var person = db.Personnel.First(p => p.Id == personnelId);

        // Kural 1: Ekipman şu an başka birine zimmetli mi?
        var openAssignment = db.Assignments.Include(a => a.Personnel)
            .FirstOrDefault(a => a.EquipmentId == equipment.Id && a.ReturnDate == null);
        if (openAssignment != null)
            return new(false, $"{equipment.Code} zaten {openAssignment.Personnel!.FirstName} {openAssignment.Personnel.LastName} üzerine zimmetli. Önce iade alınmalı.");

        // Kural 2: Ekipman depoda olmalı (bakımda/arızalı ekipman verilemez)
        if (equipment.Status != EquipmentStatus.Depoda)
            return new(false, $"{equipment.Code} şu an \"{EnumText.Of(equipment.Status)}\" durumda, zimmetlenemez.");

        // Kural 3: Personel aktif olmalı
        if (!person.IsActive)
            return new(false, $"{person.FirstName} {person.LastName} Pasif durumda, zimmet verilemez.");

        // Kural 4: Tarih, ekipmanın son iade tarihinden önce olamaz (geçmiş üst üste binmesin)
        DateTime? lastReturn = db.Assignments
            .Where(a => a.EquipmentId == equipment.Id && a.ReturnDate != null)
            .Max(a => a.ReturnDate);
        if (lastReturn != null && date < lastReturn.Value.Date)
            return new(false, $"Zimmet tarihi, ekipmanın son iade tarihinden ({lastReturn.Value:dd.MM.yyyy}) önce olamaz.", true);

        // Zimmet kaydı (INSERT) + ekipman durumu (UPDATE). Tek SaveChanges: ya ikisi birden kaydolur ya hiçbiri.
        string? cleanNote = string.IsNullOrWhiteSpace(note) ? null : note.Trim();
        db.Assignments.Add(new Assignment
        {
            EquipmentId = equipment.Id,
            PersonnelId = person.Id,
            AssignedDate = date,
            Note = cleanNote,
            AssignedByUserId = Session.CurrentUserId,   // İşlemi yapan kullanıcı
        });
        equipment.Status = EquipmentStatus.Zimmetli;
        db.SaveChanges();

        return new(true, $"{equipment.Code} → {person.FirstName} {person.LastName} üzerine zimmetlendi.");
    }

    public static ServiceResult Return(int assignmentId, DateTime date)
    {
        date = date.Date;
        if (date > DateTime.Today)
            return new(false, "İade tarihi gelecekte olamaz.", true);

        using var db = new AppDbContext();

        var assignment = db.Assignments.Include(a => a.Equipment).FirstOrDefault(a => a.Id == assignmentId);

        if (assignment == null || assignment.ReturnDate != null)
            return new(false, "Bu zimmet zaten iade alınmış.");

        if (date < assignment.AssignedDate.Date)
            return new(false, $"İade tarihi, zimmet tarihinden ({assignment.AssignedDate:dd.MM.yyyy}) önce olamaz.", true);

        // Kaydı silmiyoruz, sadece ReturnDate dolduruyoruz (UPDATE). Böylece geçmiş korunuyor.
        assignment.ReturnDate = date;
        assignment.ReturnedByUserId = Session.CurrentUserId;   // İşlemi yapan kullanıcı

        // Ekipman sadece "Zimmetli" ise Depoda olur. Bakımda/Arızalı ise durumu bozulmaz.
        if (assignment.Equipment!.Status == EquipmentStatus.Zimmetli)
            assignment.Equipment.Status = EquipmentStatus.Depoda;

        db.SaveChanges();

        return new(true, $"{assignment.Equipment.Code} iade alındı ({date:dd.MM.yyyy}).");
    }
}
