using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Avalonia.Media;
using Avalonia.Media.Imaging;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Microsoft.EntityFrameworkCore;
using SentinelAsset.App.Data;
using SentinelAsset.App.Models;
using SentinelAsset.App.Services;

namespace SentinelAsset.App.ViewModels;

// Kartın "Zimmet geçmişi" tablosundaki satır
public record EquipmentHistoryRow(string PersonName, string AssignedText, string AssignedBy, string ReturnText, string ReturnedBy, string Note);

// Ekipman Kartı: tek ekipmanın bütün bilgileri, geçmişi ve hızlı işlemleri.
public partial class EquipmentDetailViewModel : ViewModelBase
{
    private readonly int _id;
    private readonly int? _openAssignmentId;
    private readonly Action _onBack;
    private readonly Action<int> _onEdit;
    private readonly Action<string> _onChanged;   // İşlem sonrası kartı yeniden yükler (mesajla birlikte)

    // ---- Ekipman bilgileri ----
    public string Code { get; }
    public string Name { get; }
    public string Subtitle { get; }
    public string SerialNumber { get; }
    public string StatusText { get; }
    public IBrush StatusBackground { get; }
    public IBrush StatusForeground { get; }
    public string CriticalityText { get; }
    public string CreatedText { get; }
    public string HolderText { get; }
    public Bitmap QrImage { get; }

    // ---- Geçmişler ----
    public List<EquipmentHistoryRow> History { get; }
    public List<MaintenanceRow> Maintenance { get; }
    public bool HasNoHistory => History.Count == 0;
    public bool HasNoMaintenance => Maintenance.Count == 0;

    // ---- Hızlı işlem: duruma göre biri görünür ----
    public bool CanReturn { get; }       // Üzerinde açık zimmet var -> İade Al
    public bool CanAssign { get; }       // Depoda ve zimmetsiz -> Zimmetle
    public bool NoAction => !CanReturn && !CanAssign;
    public string NoActionText { get; }

    public List<PersonChoice> ActivePersonnel { get; } = new();

    // ---- Form alanları ----
    [ObservableProperty] public partial PersonChoice? SelectedPerson { get; set; }
    [ObservableProperty] public partial DateTimeOffset? ActionDate { get; set; } = DateTimeOffset.Now;
    [ObservableProperty] public partial string Note { get; set; } = "";

    // ---- Mesajlar ----
    [ObservableProperty] public partial string SuccessMessage { get; set; } = "";
    [ObservableProperty] public partial string ErrorMessage { get; set; } = "";

    public EquipmentDetailViewModel(int id, Action onBack, Action<int> onEdit, Action<string> onChanged, string? successMessage = null)
    {
        _id = id;
        _onBack = onBack;
        _onEdit = onEdit;
        _onChanged = onChanged;
        SuccessMessage = successMessage ?? "";

        using var db = new AppDbContext();

        var eq = db.Equipment.Include(e => e.Category).First(e => e.Id == id);

        Code = eq.Code;
        Name = eq.Name;
        string brandModel = $"{eq.Brand} {eq.Model}".Trim();
        Subtitle = brandModel == "" ? eq.Category?.Name ?? "-" : $"{brandModel} · {eq.Category?.Name}";
        SerialNumber = eq.SerialNumber;
        StatusText = EnumText.Of(eq.Status);
        StatusBackground = StatusStyle.Background(eq.Status);
        StatusForeground = StatusStyle.Foreground(eq.Status);
        CriticalityText = EnumText.Of(eq.Criticality);
        CreatedText = eq.CreatedAt.ToString("dd.MM.yyyy");
        QrImage = new Bitmap(new MemoryStream(QrService.CreatePng(eq.Code)));

        // Zimmet geçmişi (Assignments + Personnel JOIN), en yeni en üstte
        var assignments = db.Assignments.Include(a => a.Personnel).Include(a => a.AssignedBy).Include(a => a.ReturnedBy)
            .Where(a => a.EquipmentId == id)
            .OrderByDescending(a => a.AssignedDate).ThenByDescending(a => a.Id)
            .ToList();

        var open = assignments.FirstOrDefault(a => a.ReturnDate == null);
        _openAssignmentId = open?.Id;
        HolderText = open == null
            ? "Kimsede değil"
            : $"{open.Personnel!.FirstName} {open.Personnel.LastName} ({open.AssignedDate:dd.MM.yyyy} tarihinden beri)";

        History = assignments.Select(a => new EquipmentHistoryRow(
            $"{a.Personnel!.FirstName} {a.Personnel.LastName}",
            a.AssignedDate.ToString("dd.MM.yyyy"),
            a.AssignedBy?.FullName ?? "-",
            a.ReturnDate?.ToString("dd.MM.yyyy") ?? "Devam ediyor",
            a.ReturnedBy?.FullName ?? "-",
            a.Note ?? "-")).ToList();

        // Bakım / arıza geçmişi
        Maintenance = db.MaintenanceRecords
            .Where(m => m.EquipmentId == id)
            .OrderByDescending(m => m.RecordDate).ThenByDescending(m => m.Id)
            .ToList()
            .Select(m => new MaintenanceRow(
                m.Id, eq.Code, eq.Name, EnumText.Of(m.Type), m.Description,
                m.RecordDate.ToString("dd.MM.yyyy"),
                m.CompletedDate?.ToString("dd.MM.yyyy") ?? "-",
                m.Status)).ToList();

        // Hangi işlem yapılabilir?
        CanReturn = open != null;
        CanAssign = open == null && eq.Status == EquipmentStatus.Depoda;
        NoActionText = $"Ekipman şu an \"{StatusText}\" durumda, zimmet işlemi yapılamaz. " +
                       "Bakım / Arıza sayfasından kaydı tamamlayınca tekrar zimmetlenebilir.";

        if (CanAssign)
        {
            ActivePersonnel = db.Personnel.Where(p => p.IsActive)
                .OrderBy(p => p.FirstName).ThenBy(p => p.LastName)
                .Select(p => new PersonChoice(p.Id, p.FirstName + " " + p.LastName + " (" + p.RegistrationNo + ")"))
                .ToList();
        }
    }

    [RelayCommand] private void Back() => _onBack();
    [RelayCommand] private void Edit() => _onEdit(_id);

    // Kartın üstündeki "Zimmetle" butonu
    [RelayCommand]
    private void AssignEquipment()
    {
        ErrorMessage = "";
        if (SelectedPerson == null) { ErrorMessage = "Lütfen bir personel seçin."; return; }
        if (ActionDate == null)     { ErrorMessage = "Lütfen tarihi seçin."; return; }

        try
        {
            var result = AssignmentService.Assign(_id, SelectedPerson.Id, ActionDate.Value.Date, Note);
            if (!result.Ok) { ErrorMessage = result.Message; return; }
            _onChanged(result.Message);   // Kartı yeni durumla yeniden aç
        }
        catch (Exception)
        {
            ErrorMessage = "Zimmet kaydedilirken bir hata oluştu. Veritabanı bağlantısını kontrol edin.";
        }
    }

    // Kartın üstündeki "İade Al" butonu
    [RelayCommand]
    private void ReturnEquipment()
    {
        ErrorMessage = "";
        if (_openAssignmentId == null) return;
        if (ActionDate == null) { ErrorMessage = "Lütfen tarihi seçin."; return; }

        try
        {
            var result = AssignmentService.Return(_openAssignmentId.Value, ActionDate.Value.Date);
            if (!result.Ok) { ErrorMessage = result.Message; return; }
            _onChanged(result.Message);
        }
        catch (Exception)
        {
            ErrorMessage = "İade kaydedilirken bir hata oluştu. Veritabanı bağlantısını kontrol edin.";
        }
    }
}
