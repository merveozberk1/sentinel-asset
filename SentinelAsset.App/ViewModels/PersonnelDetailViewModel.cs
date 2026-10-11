using System;
using System.Collections.Generic;
using System.Linq;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Microsoft.EntityFrameworkCore;
using SentinelAsset.App.Data;
using SentinelAsset.App.Services;

namespace SentinelAsset.App.ViewModels;

// "Şu an üzerindeki ekipmanlar" tablosundaki satır
public record HeldEquipmentRow(string Code, string Name, string Category, string AssignedText, string Note);

// "Zimmet geçmişi" tablosundaki satır
public record HistoryRow(string Code, string Name, string AssignedText, string ReturnText);

public partial class PersonnelDetailViewModel : ViewModelBase
{
    private readonly int _id;
    private readonly Action _onBack;
    private readonly Action<int> _onEdit;

    public string FullName { get; }
    public string Subtitle { get; }
    public string Phone { get; }
    public string Email { get; }
    public string StatusText { get; }
    public string IdentityLabel { get; }
    public string IdentityText { get; }

    public List<HeldEquipmentRow> Current { get; }
    public List<int> CurrentAssignmentIds { get; }   // Tutanağa girecek zimmet kayıtları

    // PDF aktarma sonucu mesajları
    [ObservableProperty] public partial string ExportSuccess { get; set; } = "";
    [ObservableProperty] public partial string ExportError { get; set; } = "";
    public List<HistoryRow> History { get; }
    public string CurrentTitle => $"Şu an üzerindeki ekipmanlar ({Current.Count})";
    public bool HasNoCurrent => Current.Count == 0;
    public bool HasNoHistory => History.Count == 0;

    public PersonnelDetailViewModel(int id, Action onBack, Action<int> onEdit)
    {
        _id = id;
        _onBack = onBack;
        _onEdit = onEdit;

        using var db = new AppDbContext();

        var p = db.Personnel.First(x => x.Id == id);
        FullName = $"{p.FirstName} {p.LastName}";
        Subtitle = $"{p.RegistrationNo} · {p.Department}";
        Phone = PhoneCountries.Format(p.PhoneCountryCode, p.Phone);
        Email = p.Email ?? "-";
        StatusText = p.IsActive ? "Aktif" : "Pasif";
        IdentityLabel = p.IsTurkishCitizen ? "T.C. Kimlik No" : "Pasaport No";
        IdentityText = p.IdentityNumber ?? "-";

        // Personelin tüm zimmet kayıtları (Assignments + Equipment + EquipmentCategories JOIN'i)
        var all = db.Assignments
            .Include(a => a.Equipment).ThenInclude(e => e!.Category)
            .Where(a => a.PersonnelId == id)
            .OrderByDescending(a => a.AssignedDate)
            .ToList();

        // ReturnDate boş olanlar = hâlâ üzerinde
        Current = all.Where(a => a.ReturnDate == null)
            .Select(a => new HeldEquipmentRow(
                a.Equipment!.Code, a.Equipment.Name, a.Equipment.Category?.Name ?? "-",
                a.AssignedDate.ToString("dd.MM.yyyy"), a.Note ?? "-"))
            .ToList();

        CurrentAssignmentIds = all.Where(a => a.ReturnDate == null).Select(a => a.Id).ToList();

        // Geçmiş: hepsi, iade edilenler ve devam edenler
        History = all.Select(a => new HistoryRow(
                a.Equipment!.Code, a.Equipment.Name,
                a.AssignedDate.ToString("dd.MM.yyyy"),
                a.ReturnDate == null ? "Devam ediyor" : a.ReturnDate.Value.ToString("dd.MM.yyyy")))
            .ToList();
    }

    [RelayCommand] private void Back() => _onBack();
    [RelayCommand] private void Edit() => _onEdit(_id);
}
