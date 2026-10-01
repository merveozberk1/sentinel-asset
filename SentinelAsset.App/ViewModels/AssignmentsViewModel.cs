using System;
using System.Collections.Generic;
using System.Linq;
using Avalonia.Media;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Microsoft.EntityFrameworkCore;
using SentinelAsset.App.Data;
using SentinelAsset.App.Models;

namespace SentinelAsset.App.ViewModels;

// Formdaki ekipman / personel seçenekleri
public record EquipmentChoice(int Id, string Display);
public record PersonChoice(int Id, string Display);

// Tablo filtresi: sadece aktif zimmetler mi, tüm geçmiş mi?
public record AssignmentFilterOption(bool OnlyActive, string Text);

// Tablodaki bir zimmet satırı
public record AssignmentRow(
    int Id, string Code, string EquipmentName, string PersonName,
    string AssignedText, string ReturnText, string Note, bool IsOpen)
{
    public string StatusText => IsOpen ? "Zimmetli" : "İade edildi";
    public IBrush StatusBackground => Brush.Parse(IsOpen ? "#DBEAFE" : "#F1F5F9");
    public IBrush StatusForeground => Brush.Parse(IsOpen ? "#1D4ED8" : "#475569");
}

public partial class AssignmentsViewModel : ViewModelBase
{
    private readonly bool _ready;

    public List<AssignmentFilterOption> Filters { get; } = new()
    {
        new(true, "Aktif zimmetler"),
        new(false, "Tüm geçmiş"),
    };

    // ---- Yeni zimmet formu ----
    [ObservableProperty] public partial List<EquipmentChoice> AvailableEquipment { get; set; } = new();
    [ObservableProperty] public partial List<PersonChoice> ActivePersonnel { get; set; } = new();
    [ObservableProperty] public partial EquipmentChoice? SelectedEquipment { get; set; }
    [ObservableProperty] public partial PersonChoice? SelectedPerson { get; set; }
    [ObservableProperty] public partial DateTimeOffset? AssignDate { get; set; } = DateTimeOffset.Now;
    [ObservableProperty] public partial string Note { get; set; } = "";

    // ---- Mesajlar ----
    [ObservableProperty] public partial string ErrorMessage { get; set; } = "";
    [ObservableProperty] public partial string SuccessMessage { get; set; } = "";

    // ---- Tablo ----
    [ObservableProperty] public partial string SearchText { get; set; } = "";
    [ObservableProperty] public partial AssignmentFilterOption SelectedFilter { get; set; }
    [ObservableProperty] public partial List<AssignmentRow> Rows { get; set; } = new();
    [ObservableProperty] public partial string CountText { get; set; } = "";

    // ---- İade onayı ----
    [ObservableProperty] public partial AssignmentRow? PendingReturn { get; set; }
    [ObservableProperty] public partial DateTimeOffset? ReturnDateInput { get; set; } = DateTimeOffset.Now;

    public AssignmentsViewModel()
    {
        SelectedFilter = Filters[0];
        _ready = true;
        LoadChoices();
        LoadRows();
    }

    partial void OnSearchTextChanged(string value) => LoadRows();
    partial void OnSelectedFilterChanged(AssignmentFilterOption value) => LoadRows();

    // Formdaki listeler: sadece Depoda olan ekipmanlar ve aktif personeller
    private void LoadChoices()
    {
        using var db = new AppDbContext();

        AvailableEquipment = db.Equipment
            .Where(e => e.Status == EquipmentStatus.Depoda)
            .OrderBy(e => e.Code)
            .Select(e => new EquipmentChoice(e.Id, e.Code + " · " + e.Name))
            .ToList();

        ActivePersonnel = db.Personnel
            .Where(p => p.IsActive)
            .OrderBy(p => p.FirstName).ThenBy(p => p.LastName)
            .Select(p => new PersonChoice(p.Id, p.FirstName + " " + p.LastName + " (" + p.RegistrationNo + ")"))
            .ToList();
    }

    // ---------------- ZİMMETLE ----------------
    [RelayCommand]
    private void Assign()
    {
        ErrorMessage = "";
        SuccessMessage = "";

        if (SelectedEquipment == null) { ErrorMessage = "Lütfen bir ekipman seçin."; return; }
        if (SelectedPerson == null)    { ErrorMessage = "Lütfen bir personel seçin."; return; }
        if (AssignDate == null)        { ErrorMessage = "Lütfen zimmet tarihini seçin."; return; }

        DateTime date = AssignDate.Value.Date;
        if (date > DateTime.Today)
        {
            ErrorMessage = "Zimmet tarihi gelecekte olamaz.";
            return;
        }

        try
        {
            using var db = new AppDbContext();

            var equipment = db.Equipment.First(e => e.Id == SelectedEquipment.Id);
            var person = db.Personnel.First(p => p.Id == SelectedPerson.Id);

            // Kural 1: Ekipman şu an başka birine zimmetli mi?
            var openAssignment = db.Assignments.Include(a => a.Personnel)
                .FirstOrDefault(a => a.EquipmentId == equipment.Id && a.ReturnDate == null);
            if (openAssignment != null)
            {
                ErrorMessage = $"{equipment.Code} zaten {openAssignment.Personnel!.FirstName} {openAssignment.Personnel.LastName} üzerine zimmetli. Önce iade alınmalı.";
                LoadChoices();
                return;
            }

            // Kural 2: Ekipman depoda olmalı (bakımda/arızalı ekipman verilemez)
            if (equipment.Status != EquipmentStatus.Depoda)
            {
                ErrorMessage = $"{equipment.Code} şu an \"{EnumText.Of(equipment.Status)}\" durumda, zimmetlenemez.";
                LoadChoices();
                return;
            }

            // Kural 3: Personel aktif olmalı
            if (!person.IsActive)
            {
                ErrorMessage = $"{person.FirstName} {person.LastName} Pasif durumda, zimmet verilemez.";
                return;
            }

            // Kural 4: Tarih, ekipmanın son iade tarihinden önce olamaz (geçmiş üst üste binmesin)
            DateTime? lastReturn = db.Assignments
                .Where(a => a.EquipmentId == equipment.Id && a.ReturnDate != null)
                .Max(a => a.ReturnDate);
            if (lastReturn != null && date < lastReturn.Value.Date)
            {
                ErrorMessage = $"Zimmet tarihi, ekipmanın son iade tarihinden ({lastReturn.Value:dd.MM.yyyy}) önce olamaz.";
                return;
            }

            // Zimmet kaydı oluştur (INSERT) ve ekipmanın durumunu güncelle (UPDATE).
            // İkisi tek SaveChanges içinde: ya ikisi birden kaydolur ya hiçbiri.
            db.Assignments.Add(new Assignment
            {
                EquipmentId = equipment.Id,
                PersonnelId = person.Id,
                AssignedDate = date,
                Note = Note.Trim() == "" ? null : Note.Trim(),
            });
            equipment.Status = EquipmentStatus.Zimmetli;
            db.SaveChanges();

            SuccessMessage = $"{equipment.Code} → {person.FirstName} {person.LastName} üzerine zimmetlendi.";

            // Formu sıfırla, listeleri yenile
            SelectedEquipment = null;
            SelectedPerson = null;
            Note = "";
            LoadChoices();
            LoadRows();
        }
        catch (Exception)
        {
            ErrorMessage = "Zimmet kaydedilirken bir hata oluştu. Veritabanı bağlantısını kontrol edin.";
        }
    }

    // ---------------- İADE AL ----------------
    // "İade Al" butonu: önce iade tarihini soran onay çubuğunu açar.
    [RelayCommand]
    private void ReturnEquipment(AssignmentRow row)
    {
        ErrorMessage = "";
        SuccessMessage = "";
        ReturnDateInput = DateTimeOffset.Now;
        PendingReturn = row;
    }

    [RelayCommand]
    private void CancelReturn() => PendingReturn = null;

    [RelayCommand]
    private void ConfirmReturn()
    {
        if (PendingReturn == null) return;

        if (ReturnDateInput == null) { ErrorMessage = "Lütfen iade tarihini seçin."; return; }
        DateTime date = ReturnDateInput.Value.Date;

        if (date > DateTime.Today)
        {
            ErrorMessage = "İade tarihi gelecekte olamaz.";
            return;
        }

        try
        {
            using var db = new AppDbContext();

            var assignment = db.Assignments.Include(a => a.Equipment)
                .FirstOrDefault(a => a.Id == PendingReturn.Id);

            if (assignment == null || assignment.ReturnDate != null)
            {
                ErrorMessage = "Bu zimmet zaten iade alınmış.";
                PendingReturn = null;
                LoadRows();
                return;
            }

            if (date < assignment.AssignedDate.Date)
            {
                ErrorMessage = $"İade tarihi, zimmet tarihinden ({assignment.AssignedDate:dd.MM.yyyy}) önce olamaz.";
                return;
            }

            // Kaydı silmiyoruz, sadece ReturnDate dolduruyoruz (UPDATE). Böylece geçmiş korunuyor.
            assignment.ReturnDate = date;

            // Ekipman sadece "Zimmetli" ise Depoda olur. Bakımda/Arızalı ise durumu bozulmaz.
            if (assignment.Equipment!.Status == EquipmentStatus.Zimmetli)
                assignment.Equipment.Status = EquipmentStatus.Depoda;

            db.SaveChanges();

            SuccessMessage = $"{assignment.Equipment.Code} iade alındı ({date:dd.MM.yyyy}).";
            PendingReturn = null;
            LoadChoices();
            LoadRows();
        }
        catch (Exception)
        {
            ErrorMessage = "İade kaydedilirken bir hata oluştu. Veritabanı bağlantısını kontrol edin.";
        }
    }

    // ---------------- TABLO ----------------
    private void LoadRows()
    {
        if (!_ready) return;

        using var db = new AppDbContext();

        // Assignments, Equipment ve Personnel tablolarını JOIN eder
        var query = db.Assignments
            .Include(a => a.Equipment).Include(a => a.Personnel)
            .AsQueryable();

        if (SelectedFilter.OnlyActive)
            query = query.Where(a => a.ReturnDate == null);

        string search = SearchText.Trim();
        if (search != "")
        {
            string like = $"%{search}%";
            query = query.Where(a =>
                EF.Functions.ILike(a.Equipment!.Code, like) ||
                EF.Functions.ILike(a.Equipment.Name, like) ||
                EF.Functions.ILike(a.Personnel!.FirstName + " " + a.Personnel.LastName, like));
        }

        var list = query
            .OrderByDescending(a => a.AssignedDate).ThenByDescending(a => a.Id)
            .Take(200)
            .ToList();

        Rows = list.Select(a => new AssignmentRow(
            a.Id, a.Equipment!.Code, a.Equipment.Name,
            $"{a.Personnel!.FirstName} {a.Personnel.LastName}",
            a.AssignedDate.ToString("dd.MM.yyyy"),
            a.ReturnDate?.ToString("dd.MM.yyyy") ?? "-",
            a.Note ?? "-",
            a.ReturnDate == null)).ToList();

        CountText = SelectedFilter.OnlyActive
            ? $"{Rows.Count} aktif zimmet"
            : $"{Rows.Count} kayıt listeleniyor";
    }
}
