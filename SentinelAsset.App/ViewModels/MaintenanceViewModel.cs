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

public record TypeOption(MaintenanceType Value, string Text);

// Tablo filtresi. Key: "open" (açık/devam eden), "done" (tamamlanan), "all" (tümü)
public record MaintenanceFilterOption(string Key, string Text);

// Tablodaki bir bakım/arıza satırı
public record MaintenanceRow(
    int Id, string Code, string EquipmentName, string TypeText, string Description,
    string RecordText, string CompletedText, MaintenanceStatus Status)
{
    public string StatusText => EnumText.Of(Status);

    public IBrush StatusBackground => Brush.Parse(Status switch
    {
        MaintenanceStatus.Acik    => "#FEE2E2",
        MaintenanceStatus.Bakimda => "#FEF3C7",
        _                         => "#DCFCE7",
    });

    public IBrush StatusForeground => Brush.Parse(Status switch
    {
        MaintenanceStatus.Acik    => "#B91C1C",
        MaintenanceStatus.Bakimda => "#B45309",
        _                         => "#15803D",
    });

    // Hangi butonlar görünsün?
    public bool CanStart => Status == MaintenanceStatus.Acik;
    public bool CanComplete => Status != MaintenanceStatus.Tamamlandi;
}

public partial class MaintenanceViewModel : ViewModelBase
{
    private readonly bool _ready;

    public List<TypeOption> TypeOptions { get; } = new()
    {
        new(MaintenanceType.Ariza, "Arıza"),
        new(MaintenanceType.Bakim, "Bakım"),
    };

    public List<MaintenanceFilterOption> Filters { get; } = new()
    {
        new("open", "Açık / devam eden"),
        new("done", "Tamamlanan"),
        new("all",  "Tümü"),
    };

    // ---- Yeni kayıt formu ----
    [ObservableProperty] public partial List<EquipmentChoice> EquipmentChoices { get; set; } = new();
    [ObservableProperty] public partial EquipmentChoice? SelectedEquipment { get; set; }
    [ObservableProperty] public partial TypeOption SelectedType { get; set; }
    [ObservableProperty] public partial string Description { get; set; } = "";
    [ObservableProperty] public partial DateTimeOffset? RecordDate { get; set; } = DateTimeOffset.Now;

    // ---- Mesajlar ----
    [ObservableProperty] public partial string ErrorMessage { get; set; } = "";
    [ObservableProperty] public partial string SuccessMessage { get; set; } = "";

    // ---- Tablo ----
    [ObservableProperty] public partial string SearchText { get; set; } = "";
    [ObservableProperty] public partial MaintenanceFilterOption SelectedFilter { get; set; }
    [ObservableProperty] public partial List<MaintenanceRow> Rows { get; set; } = new();
    [ObservableProperty] public partial string CountText { get; set; } = "";

    // ---- Tamamlama onayı ----
    [ObservableProperty] public partial MaintenanceRow? PendingComplete { get; set; }
    [ObservableProperty] public partial DateTimeOffset? CompleteDateInput { get; set; } = DateTimeOffset.Now;

    public MaintenanceViewModel()
    {
        SelectedType = TypeOptions[0];
        SelectedFilter = Filters[0];
        _ready = true;
        LoadChoices();
        LoadRows();
    }

    partial void OnSearchTextChanged(string value) => LoadRows();
    partial void OnSelectedFilterChanged(MaintenanceFilterOption value) => LoadRows();

    // Formdaki ekipman listesi: şu an açık (tamamlanmamış) kaydı olmayan ekipmanlar
    private void LoadChoices()
    {
        using var db = new AppDbContext();

        var list = db.Equipment
            .Where(e => !e.MaintenanceRecords.Any(m => m.Status != MaintenanceStatus.Tamamlandi))
            .OrderBy(e => e.Code)
            .Select(e => new { e.Id, e.Code, e.Name, e.Status })
            .ToList();

        EquipmentChoices = list
            .Select(e => new EquipmentChoice(e.Id, $"{e.Code} · {e.Name} ({EnumText.Of(e.Status)})"))
            .ToList();
    }

    // ---------------- YENİ KAYIT ----------------
    [RelayCommand]
    private void Save()
    {
        ErrorMessage = "";
        SuccessMessage = "";

        if (SelectedEquipment == null) { ErrorMessage = "Lütfen bir ekipman seçin."; return; }
        if (Description.Trim() == "")  { ErrorMessage = "Açıklama boş bırakılamaz."; return; }
        if (RecordDate == null)        { ErrorMessage = "Lütfen kayıt tarihini seçin."; return; }

        DateTime date = RecordDate.Value.Date;
        if (date > DateTime.Today)
        {
            ErrorMessage = "Kayıt tarihi gelecekte olamaz.";
            return;
        }

        try
        {
            using var db = new AppDbContext();
            var equipment = db.Equipment.First(e => e.Id == SelectedEquipment.Id);

            // Kural: Aynı ekipman için aynı anda sadece bir açık kayıt olabilir.
            if (db.MaintenanceRecords.Any(m => m.EquipmentId == equipment.Id && m.Status != MaintenanceStatus.Tamamlandi))
            {
                ErrorMessage = $"{equipment.Code} için zaten açık bir bakım/arıza kaydı var. Önce onu tamamlayın.";
                LoadChoices();
                return;
            }

            bool isFault = SelectedType.Value == MaintenanceType.Ariza;

            // Arıza: kayıt "Açık", ekipman "Arızalı". Bakım: kayıt "Bakımda", ekipman "Bakımda".
            db.MaintenanceRecords.Add(new MaintenanceRecord
            {
                EquipmentId = equipment.Id,
                Type = SelectedType.Value,
                Description = Description.Trim(),
                RecordDate = date,
                Status = isFault ? MaintenanceStatus.Acik : MaintenanceStatus.Bakimda,
                CreatedByUserId = Session.CurrentUserId,   // İşlemi yapan kullanıcı
            });
            equipment.Status = isFault ? EquipmentStatus.Arizali : EquipmentStatus.Bakimda;
            db.SaveChanges();

            SuccessMessage = isFault
                ? $"{equipment.Code} için arıza kaydı oluşturuldu. Ekipman durumu: Arızalı."
                : $"{equipment.Code} bakıma alındı. Ekipman durumu: Bakımda.";

            SelectedEquipment = null;
            Description = "";
            LoadChoices();
            LoadRows();
        }
        catch (Exception)
        {
            ErrorMessage = "Kayıt oluşturulurken bir hata oluştu. Veritabanı bağlantısını kontrol edin.";
        }
    }

    // ---------------- BAKIMA AL (açık arıza -> bakımda) ----------------
    [RelayCommand]
    private void StartMaintenance(MaintenanceRow row)
    {
        ErrorMessage = "";
        SuccessMessage = "";

        try
        {
            using var db = new AppDbContext();
            var record = db.MaintenanceRecords.Include(m => m.Equipment).FirstOrDefault(m => m.Id == row.Id);

            if (record == null || record.Status != MaintenanceStatus.Acik)
            {
                ErrorMessage = "Bu kayıt artık \"Açık\" durumda değil.";
                LoadRows();
                return;
            }

            record.Status = MaintenanceStatus.Bakimda;
            record.Equipment!.Status = EquipmentStatus.Bakimda;
            db.SaveChanges();

            SuccessMessage = $"{record.Equipment.Code} bakıma alındı.";
            LoadChoices();
            LoadRows();
        }
        catch (Exception)
        {
            ErrorMessage = "İşlem sırasında bir hata oluştu.";
        }
    }

    // ---------------- TAMAMLANDI ----------------
    // "Tamamlandı" butonu: önce tamamlanma tarihini soran onay çubuğunu açar.
    [RelayCommand]
    private void Complete(MaintenanceRow row)
    {
        ErrorMessage = "";
        SuccessMessage = "";
        CompleteDateInput = DateTimeOffset.Now;
        PendingComplete = row;
    }

    [RelayCommand]
    private void CancelComplete() => PendingComplete = null;

    [RelayCommand]
    private void ConfirmComplete()
    {
        if (PendingComplete == null) return;

        if (CompleteDateInput == null) { ErrorMessage = "Lütfen tamamlanma tarihini seçin."; return; }
        DateTime date = CompleteDateInput.Value.Date;

        if (date > DateTime.Today)
        {
            ErrorMessage = "Tamamlanma tarihi gelecekte olamaz.";
            return;
        }

        try
        {
            using var db = new AppDbContext();
            var record = db.MaintenanceRecords.Include(m => m.Equipment)
                .FirstOrDefault(m => m.Id == PendingComplete.Id);

            if (record == null || record.Status == MaintenanceStatus.Tamamlandi)
            {
                ErrorMessage = "Bu kayıt zaten tamamlanmış.";
                PendingComplete = null;
                LoadRows();
                return;
            }

            if (date < record.RecordDate.Date)
            {
                ErrorMessage = $"Tamamlanma tarihi, kayıt tarihinden ({record.RecordDate:dd.MM.yyyy}) önce olamaz.";
                return;
            }

            record.Status = MaintenanceStatus.Tamamlandi;
            record.CompletedDate = date;
            record.CompletedByUserId = Session.CurrentUserId;   // İşlemi yapan kullanıcı

            // Ekipman geri döner: üzerinde zimmet varsa Zimmetli, yoksa Depoda.
            bool stillAssigned = db.Assignments.Any(a => a.EquipmentId == record.EquipmentId && a.ReturnDate == null);
            record.Equipment!.Status = stillAssigned ? EquipmentStatus.Zimmetli : EquipmentStatus.Depoda;

            db.SaveChanges();

            SuccessMessage = $"{record.Equipment.Code} için kayıt tamamlandı. Ekipman durumu: {EnumText.Of(record.Equipment.Status)}.";
            PendingComplete = null;
            LoadChoices();
            LoadRows();
        }
        catch (Exception)
        {
            ErrorMessage = "Kayıt tamamlanırken bir hata oluştu.";
        }
    }

    // ---------------- TABLO ----------------
    private void LoadRows()
    {
        if (!_ready) return;

        using var db = new AppDbContext();

        // MaintenanceRecords ve Equipment tablolarını JOIN eder
        var query = db.MaintenanceRecords.Include(m => m.Equipment).AsQueryable();

        if (SelectedFilter.Key == "open")
            query = query.Where(m => m.Status != MaintenanceStatus.Tamamlandi);
        else if (SelectedFilter.Key == "done")
            query = query.Where(m => m.Status == MaintenanceStatus.Tamamlandi);

        string search = SearchText.Trim();
        if (search != "")
        {
            string like = $"%{search}%";
            query = query.Where(m =>
                EF.Functions.ILike(m.Equipment!.Code, like) ||
                EF.Functions.ILike(m.Equipment.Name, like) ||
                EF.Functions.ILike(m.Description, like));
        }

        var list = query
            .OrderByDescending(m => m.RecordDate).ThenByDescending(m => m.Id)
            .Take(200)
            .ToList();

        Rows = list.Select(m => new MaintenanceRow(
            m.Id, m.Equipment!.Code, m.Equipment.Name, EnumText.Of(m.Type), m.Description,
            m.RecordDate.ToString("dd.MM.yyyy"),
            m.CompletedDate?.ToString("dd.MM.yyyy") ?? "-",
            m.Status)).ToList();

        CountText = $"{Rows.Count} kayıt listeleniyor";
    }
}
