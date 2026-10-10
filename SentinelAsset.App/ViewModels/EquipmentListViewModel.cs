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

// Tablodaki bir satır
public record EquipmentRow(
    int Id, string Code, string Name, string Category, string Brand, string Model,
    string SerialNumber, string Holder, EquipmentStatus Status, string Criticality)
{
    public string StatusText => EnumText.Of(Status);

    // Durum etiketinin renkleri (liste ve ekipman kartı aynı renkleri kullanır)
    public IBrush StatusBackground => StatusStyle.Background(Status);
    public IBrush StatusForeground => StatusStyle.Foreground(Status);
}

// Filtre kutularındaki seçenekler. Id/Value null ise "Tümü" demek.
public record CategoryOption(int? Id, string Name);
public record StatusOption(EquipmentStatus? Value, string Text);

public partial class EquipmentListViewModel : ViewModelBase
{
    private readonly bool _ready;
    private readonly Action _onNew;
    private readonly Action<int> _onEdit;
    private readonly Action<int> _onDetail;

    public List<CategoryOption> Categories { get; }
    public List<StatusOption> Statuses { get; }

    [ObservableProperty]
    public partial string SearchText { get; set; } = "";

    [ObservableProperty]
    public partial CategoryOption SelectedCategory { get; set; }

    [ObservableProperty]
    public partial StatusOption SelectedStatus { get; set; }

    [ObservableProperty]
    public partial List<EquipmentRow> Rows { get; set; } = new();

    [ObservableProperty]
    public partial string CountText { get; set; } = "";

    // Silinmesi için onay beklenen satır (boşsa onay çubuğu görünmez)
    [ObservableProperty]
    public partial EquipmentRow? PendingDelete { get; set; }

    // Silme sonucu veya uyarı mesajı
    [ObservableProperty]
    public partial string MessageText { get; set; } = "";

    // "Kod ile bul" kutusu: kodu yazıp Enter'a basınca (veya QR okuyucu yazınca) ekipman kartı açılır
    [ObservableProperty]
    public partial string FindCode { get; set; } = "";

    // QR panelinde gösterilen ekipman ve görseli (boşsa panel görünmez)
    [ObservableProperty]
    public partial EquipmentRow? QrRow { get; set; }

    [ObservableProperty]
    public partial Bitmap? QrImage { get; set; }

    // PNG olarak kaydederken kullanılan ham görsel verisi
    public byte[]? QrPngBytes { get; private set; }

    public EquipmentListViewModel(Action onNew, Action<int> onEdit, Action<int> onDetail)
    {
        _onNew = onNew;
        _onEdit = onEdit;
        _onDetail = onDetail;

        using (var db = new AppDbContext())
        {
            Categories = new List<CategoryOption> { new(null, "Tüm kategoriler") };
            Categories.AddRange(db.EquipmentCategories.OrderBy(c => c.Name)
                .Select(c => new CategoryOption(c.Id, c.Name)).ToList());
        }

        Statuses = new List<StatusOption> { new(null, "Tüm durumlar") };
        foreach (var s in new[] { EquipmentStatus.Depoda, EquipmentStatus.Zimmetli, EquipmentStatus.Bakimda, EquipmentStatus.Arizali })
            Statuses.Add(new StatusOption(s, EnumText.Of(s)));

        SelectedCategory = Categories[0];
        SelectedStatus = Statuses[0];

        _ready = true;   // Başlangıç ayarları bitti, artık filtre değişince listeyi yenile
        Load();
    }

    // Arama veya filtre değişince liste otomatik yenilenir.
    partial void OnSearchTextChanged(string value) => Load();
    partial void OnSelectedCategoryChanged(CategoryOption value) => Load();
    partial void OnSelectedStatusChanged(StatusOption value) => Load();

    [RelayCommand]
    private void New() => _onNew();

    [RelayCommand]
    private void Edit(EquipmentRow row) => _onEdit(row.Id);

    [RelayCommand]
    private void Detail(EquipmentRow row) => _onDetail(row.Id);

    // Kodu tam eşleşen ekipmanın kartını açar. QR okuyucu da kodu bu kutuya yazıp Enter'a basar.
    [RelayCommand]
    private void Find()
    {
        string code = FindCode.Trim();
        if (code == "") return;

        using var db = new AppDbContext();
        // SQL karşılığı: SELECT "Id" FROM "Equipment" WHERE UPPER("Code") = UPPER(@code)
        int? id = db.Equipment
            .Where(e => e.Code.ToUpper() == code.ToUpper())
            .Select(e => (int?)e.Id)
            .FirstOrDefault();

        if (id == null)
        {
            QrRow = null;
            PendingDelete = null;
            MessageText = $"\"{code}\" kodlu ekipman bulunamadı.";
            return;
        }

        _onDetail(id.Value);
    }

    // "QR" butonu: ekipman kodundan QR üretir ve paneli açar.
    [RelayCommand]
    private void ShowQr(EquipmentRow row)
    {
        PendingDelete = null;
        MessageText = "";

        QrPngBytes = QrService.CreatePng(row.Code);
        QrImage = new Bitmap(new MemoryStream(QrPngBytes));
        QrRow = row;
    }

    [RelayCommand]
    private void CloseQr()
    {
        QrRow = null;
        QrImage = null;
        QrPngBytes = null;
    }

    // "Sil" butonu: hemen silmez, önce onay ister.
    [RelayCommand]
    private void Delete(EquipmentRow row)
    {
        MessageText = "";
        PendingDelete = row;
    }

    [RelayCommand]
    private void CancelDelete() => PendingDelete = null;

    [RelayCommand]
    private void ConfirmDelete()
    {
        if (PendingDelete == null) return;
        string code = PendingDelete.Code;

        try
        {
            using var db = new AppDbContext();
            var eq = db.Equipment.FirstOrDefault(e => e.Id == PendingDelete.Id);

            if (eq != null)
            {
                // Zimmet veya bakım geçmişi varsa silinmez, geçmiş korunur.
                bool hasHistory = db.Assignments.Any(a => a.EquipmentId == eq.Id)
                               || db.MaintenanceRecords.Any(m => m.EquipmentId == eq.Id);
                if (hasHistory)
                {
                    MessageText = $"{code} silinemedi: zimmet veya bakım geçmişi var. Geçmiş kayıtlar korunur.";
                    PendingDelete = null;
                    return;
                }

                db.Equipment.Remove(eq);   // DELETE
                db.SaveChanges();
                MessageText = $"{code} silindi.";
            }
        }
        catch (Exception)
        {
            MessageText = $"{code} silinirken bir hata oluştu.";
        }

        PendingDelete = null;
        Load();
    }

    private void Load()
    {
        if (!_ready) return;

        using var db = new AppDbContext();

        // Sorgu parça parça kurulur; her koşul SQL'deki WHERE'e eklenir.
        var query = db.Equipment.AsQueryable();

        string search = SearchText.Trim();
        if (search != "")
        {
            string like = $"%{search}%";
            query = query.Where(e =>
                EF.Functions.ILike(e.Code, like) ||
                EF.Functions.ILike(e.Name, like) ||
                EF.Functions.ILike(e.Brand!, like) ||
                EF.Functions.ILike(e.Model!, like) ||
                EF.Functions.ILike(e.SerialNumber, like));
        }

        if (SelectedCategory.Id != null)
            query = query.Where(e => e.CategoryId == SelectedCategory.Id);

        if (SelectedStatus.Value != null)
            query = query.Where(e => e.Status == SelectedStatus.Value);

        // ORDER BY Code. Kimde olduğu: iade edilmemiş (ReturnDate boş) zimmet kaydındaki personel.
        var data = query
            .OrderBy(e => e.Code)
            .Select(e => new
            {
                e.Id, e.Code, e.Name,
                Category = e.Category!.Name,
                e.Brand, e.Model, e.SerialNumber, e.Status, e.Criticality,
                Holder = e.Assignments
                    .Where(a => a.ReturnDate == null)
                    .Select(a => a.Personnel!.FirstName + " " + a.Personnel.LastName)
                    .FirstOrDefault()
            })
            .ToList();

        Rows = data.Select(x => new EquipmentRow(
            x.Id, x.Code, x.Name, x.Category, x.Brand ?? "-", x.Model ?? "-",
            x.SerialNumber, x.Holder ?? "-", x.Status, EnumText.Of(x.Criticality))).ToList();

        CountText = $"{Rows.Count} ekipman listeleniyor";
    }
}
