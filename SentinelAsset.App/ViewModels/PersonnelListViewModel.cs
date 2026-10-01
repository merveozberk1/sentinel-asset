using System;
using System.Collections.Generic;
using System.Linq;
using Avalonia.Media;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Microsoft.EntityFrameworkCore;
using SentinelAsset.App.Data;
using SentinelAsset.App.Services;

namespace SentinelAsset.App.ViewModels;

// Tablodaki bir satır
public record PersonnelRow(
    int Id, string RegistrationNo, string FullName, string Department,
    string Phone, string Email, bool IsActive, int EquipmentCount)
{
    public string StatusText => IsActive ? "Aktif" : "Pasif";
    public IBrush StatusBackground => Brush.Parse(IsActive ? "#DCFCE7" : "#F1F5F9");
    public IBrush StatusForeground => Brush.Parse(IsActive ? "#15803D" : "#475569");
}

// Durum filtresi seçenekleri. Value null ise "Tümü" demek.
public record ActiveOption(bool? Value, string Text);

public partial class PersonnelListViewModel : ViewModelBase
{
    private readonly bool _ready;
    private readonly Action _onNew;
    private readonly Action<int> _onEdit;
    private readonly Action<int> _onDetail;

    public List<ActiveOption> Statuses { get; } = new()
    {
        new(null, "Tüm durumlar"),
        new(true, "Aktif"),
        new(false, "Pasif"),
    };

    [ObservableProperty] public partial string SearchText { get; set; } = "";
    [ObservableProperty] public partial ActiveOption SelectedStatus { get; set; }
    [ObservableProperty] public partial List<PersonnelRow> Rows { get; set; } = new();
    [ObservableProperty] public partial string CountText { get; set; } = "";
    [ObservableProperty] public partial PersonnelRow? PendingDelete { get; set; }
    [ObservableProperty] public partial string MessageText { get; set; } = "";

    public PersonnelListViewModel(Action onNew, Action<int> onEdit, Action<int> onDetail)
    {
        _onNew = onNew;
        _onEdit = onEdit;
        _onDetail = onDetail;

        SelectedStatus = Statuses[0];
        _ready = true;
        Load();
    }

    partial void OnSearchTextChanged(string value) => Load();
    partial void OnSelectedStatusChanged(ActiveOption value) => Load();

    [RelayCommand] private void New() => _onNew();
    [RelayCommand] private void Edit(PersonnelRow row) => _onEdit(row.Id);
    [RelayCommand] private void Detail(PersonnelRow row) => _onDetail(row.Id);

    [RelayCommand]
    private void Delete(PersonnelRow row)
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
        string name = PendingDelete.FullName;

        try
        {
            using var db = new AppDbContext();
            var person = db.Personnel.FirstOrDefault(p => p.Id == PendingDelete.Id);

            if (person != null)
            {
                // Zimmet geçmişi varsa silinmez; Pasif yapılması önerilir.
                if (db.Assignments.Any(a => a.PersonnelId == person.Id))
                {
                    MessageText = $"{name} silinemedi: zimmet geçmişi var. Bunun yerine personeli Pasif yapabilirsiniz.";
                    PendingDelete = null;
                    return;
                }

                db.Personnel.Remove(person);   // DELETE
                db.SaveChanges();
                MessageText = $"{name} silindi.";
            }
        }
        catch (Exception)
        {
            MessageText = $"{name} silinirken bir hata oluştu.";
        }

        PendingDelete = null;
        Load();
    }

    private void Load()
    {
        if (!_ready) return;

        using var db = new AppDbContext();
        var query = db.Personnel.AsQueryable();

        string search = SearchText.Trim();
        if (search != "")
        {
            string like = $"%{search}%";
            query = query.Where(p =>
                EF.Functions.ILike(p.RegistrationNo, like) ||
                EF.Functions.ILike(p.FirstName, like) ||
                EF.Functions.ILike(p.LastName, like) ||
                EF.Functions.ILike(p.FirstName + " " + p.LastName, like) ||
                EF.Functions.ILike(p.Department, like));
        }

        if (SelectedStatus.Value != null)
            query = query.Where(p => p.IsActive == SelectedStatus.Value);

        // Üzerindeki ekipman sayısı: iade edilmemiş zimmetlerin COUNT'u
        var data = query
            .OrderBy(p => p.RegistrationNo)
            .Select(p => new
            {
                p.Id, p.RegistrationNo, p.FirstName, p.LastName, p.Department,
                p.PhoneCountryCode, p.Phone, p.Email, p.IsActive,
                EquipmentCount = p.Assignments.Count(a => a.ReturnDate == null)
            })
            .ToList();

        Rows = data.Select(x => new PersonnelRow(
            x.Id, x.RegistrationNo, $"{x.FirstName} {x.LastName}", x.Department,
            PhoneCountries.Format(x.PhoneCountryCode, x.Phone), x.Email ?? "-", x.IsActive, x.EquipmentCount)).ToList();

        CountText = $"{Rows.Count} personel listeleniyor";
    }
}
