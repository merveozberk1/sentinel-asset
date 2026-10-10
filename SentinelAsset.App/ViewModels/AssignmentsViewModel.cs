using System;
using System.Collections.Generic;
using System.Linq;
using Avalonia.Media;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Microsoft.EntityFrameworkCore;
using SentinelAsset.App.Data;
using SentinelAsset.App.Models;
using SentinelAsset.App.Services;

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
    // Kurallar AssignmentService içinde. Burada sadece boş alan kontrolü ve ekranı güncelleme var.
    [RelayCommand]
    private void Assign()
    {
        ErrorMessage = "";
        SuccessMessage = "";

        if (SelectedEquipment == null) { ErrorMessage = "Lütfen bir ekipman seçin."; return; }
        if (SelectedPerson == null)    { ErrorMessage = "Lütfen bir personel seçin."; return; }
        if (AssignDate == null)        { ErrorMessage = "Lütfen zimmet tarihini seçin."; return; }

        try
        {
            var result = AssignmentService.Assign(SelectedEquipment.Id, SelectedPerson.Id, AssignDate.Value.Date, Note);

            if (!result.Ok)
            {
                ErrorMessage = result.Message;
                LoadChoices();   // Listeler eskimiş olabilir (başkası ekipmanı zimmetlemiş olabilir)
                return;
            }

            SuccessMessage = result.Message;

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

        try
        {
            var result = AssignmentService.Return(PendingReturn.Id, ReturnDateInput.Value.Date);

            if (!result.Ok)
            {
                ErrorMessage = result.Message;
                if (!result.IsDateError)
                {
                    // Zimmet zaten iade alınmış: onay çubuğunu kapat, tabloyu yenile
                    PendingReturn = null;
                    LoadRows();
                }
                return;
            }

            SuccessMessage = result.Message;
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
