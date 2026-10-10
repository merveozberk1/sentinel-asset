using System;
using System.Collections.Generic;
using System.Linq;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using SentinelAsset.App.Data;
using SentinelAsset.App.Models;
using SentinelAsset.App.Services;

namespace SentinelAsset.App.ViewModels;

// Uyruk seçeneği: T.C. vatandaşı mı, yabancı uyruklu mu?
public record NationalityOption(bool IsTurkish, string Text);

// Yeni personel ekleme ve mevcut personeli düzenleme formu
public partial class PersonnelFormViewModel : ViewModelBase
{
    private readonly int? _id;          // null = yeni personel
    private readonly Action _onDone;

    public string Title { get; }

    public List<ActiveOption> StatusOptions { get; } = new()
    {
        new(true, "Aktif"),
        new(false, "Pasif"),
    };

    public List<NationalityOption> NationalityOptions { get; } = new()
    {
        new(true, "T.C. Vatandaşı"),
        new(false, "Yabancı Uyruklu"),
    };

    public List<CountryOption> Countries => PhoneCountries.All;

    [ObservableProperty] public partial string RegistrationNo { get; set; } = "";
    [ObservableProperty] public partial string FirstName { get; set; } = "";
    [ObservableProperty] public partial string LastName { get; set; } = "";
    [ObservableProperty] public partial string Department { get; set; } = "";
    [ObservableProperty] public partial string IdentityNumber { get; set; } = "";
    [ObservableProperty] public partial string Phone { get; set; } = "";
    [ObservableProperty] public partial string Email { get; set; } = "";
    [ObservableProperty] public partial CountryOption SelectedCountry { get; set; }
    [ObservableProperty] public partial ActiveOption SelectedStatus { get; set; }
    [ObservableProperty] public partial string ErrorMessage { get; set; } = "";

    // Uyruk değişince kimlik alanının etiketi de değişir (T.C. Kimlik No <-> Pasaport No)
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(IdentityLabel))]
    [NotifyPropertyChangedFor(nameof(IdentityPlaceholder))]
    public partial NationalityOption SelectedNationality { get; set; }

    public string IdentityLabel => SelectedNationality.IsTurkish ? "T.C. Kimlik No" : "Pasaport No";
    public string IdentityPlaceholder => SelectedNationality.IsTurkish ? "11 haneli" : "6-9 karakter, harf/rakam";

    public PersonnelFormViewModel(int? id, Action onDone)
    {
        _id = id;
        _onDone = onDone;
        Title = id == null ? "Yeni Personel" : "Personeli Düzenle";

        // Varsayılanlar: Aktif, T.C. vatandaşı, Türkiye (+90)
        SelectedStatus = StatusOptions[0];
        SelectedNationality = NationalityOptions[0];
        SelectedCountry = PhoneCountries.Turkey;

        using var db = new AppDbContext();

        if (id == null)
        {
            // Bir sonraki sicil numarasını öner (P-009 gibi)
            int max = db.Personnel.Select(p => p.RegistrationNo).ToList()
                .Select(r => int.TryParse(r.Replace("P-", ""), out int n) ? n : 0)
                .DefaultIfEmpty(0).Max();
            RegistrationNo = $"P-{max + 1:000}";
        }
        else
        {
            var p = db.Personnel.First(x => x.Id == id);
            RegistrationNo = p.RegistrationNo;
            FirstName = p.FirstName;
            LastName = p.LastName;
            Department = p.Department;
            IdentityNumber = p.IdentityNumber ?? "";
            Phone = p.Phone ?? "";
            Email = p.Email ?? "";
            SelectedStatus = StatusOptions.First(o => o.Value == p.IsActive);
            SelectedNationality = NationalityOptions.First(o => o.IsTurkish == p.IsTurkishCitizen);
            SelectedCountry = PhoneCountries.All.FirstOrDefault(c => c.Code == p.PhoneCountryCode)
                              ?? PhoneCountries.Turkey;
        }
    }

    [RelayCommand]
    private void Save()
    {
        string regNo = RegistrationNo.Trim().ToUpperInvariant();      // p-009 -> P-009
        string first = TextFormat.TitleCase(FirstName);               // ahmet -> Ahmet
        string last = TextFormat.TitleCase(LastName);
        string dept = TextFormat.TitleCase(Department);               // bilgi işlem -> Bilgi İşlem
        string email = Email.Trim().ToLowerInvariant();
        string identity = IdentityNumber.Trim().Replace(" ", "");
        bool isTurkish = SelectedNationality.IsTurkish;
        bool isActive = SelectedStatus.Value == true;

        // --- Doğrulama ---
        if (regNo == "" || first == "" || last == "" || dept == "")
        {
            ErrorMessage = "Sicil no, ad, soyad ve birim boş bırakılamaz.";
            return;
        }

        if (identity == "")
        {
            ErrorMessage = $"{IdentityLabel} boş bırakılamaz.";
            return;
        }
        if (isTurkish && !IdentityValidator.IsValidTc(identity))
        {
            ErrorMessage = "T.C. Kimlik No geçersiz. 11 haneli ve geçerli bir kimlik numarası olmalı.";
            return;
        }
        if (!isTurkish && !IdentityValidator.IsValidPassport(identity))
        {
            ErrorMessage = "Pasaport numarası geçersiz. 6-9 karakter olmalı, sadece harf ve rakam içerebilir.";
            return;
        }
        if (!isTurkish) identity = identity.ToUpperInvariant();

        // Telefon boş bırakılabilir, yazılırsa seçilen ülkeye göre geçerli olmalı
        string? phone = null;
        if (Phone.Trim() != "")
        {
            phone = PhoneCountries.Normalize(Phone);
            if (!PhoneCountries.IsValid(SelectedCountry, phone))
            {
                ErrorMessage = $"Telefon numarası {SelectedCountry.Name} ({SelectedCountry.Code}) için geçerli değil: {SelectedCountry.Hint}.";
                return;
            }
        }

        if (email != "" && (!email.Contains('@') || !email.Contains('.')))
        {
            ErrorMessage = "E-posta adresi geçerli görünmüyor.";
            return;
        }

        try
        {
            using var db = new AppDbContext();
            int selfId = _id ?? 0;

            if (db.Personnel.Any(p => p.RegistrationNo == regNo && p.Id != selfId))
            {
                ErrorMessage = $"{regNo} sicil numarası başka bir personelde kullanılıyor.";
                return;
            }

            if (db.Personnel.Any(p => p.IdentityNumber == identity && p.Id != selfId))
            {
                ErrorMessage = $"Bu {IdentityLabel} başka bir personelde kayıtlı.";
                return;
            }

            // Üzerinde ekipman olan personel Pasif yapılamaz.
            if (_id != null && !isActive &&
                db.Assignments.Any(a => a.PersonnelId == _id && a.ReturnDate == null))
            {
                ErrorMessage = "Üzerinde zimmetli ekipman olan personel Pasif yapılamaz. Önce ekipmanları iade alın.";
                return;
            }

            Personnel person;
            if (_id == null)
            {
                person = new Personnel();     // INSERT
                db.Personnel.Add(person);
            }
            else
            {
                person = db.Personnel.First(p => p.Id == _id);   // UPDATE
            }

            person.RegistrationNo = regNo;
            person.FirstName = first;
            person.LastName = last;
            person.Department = dept;
            person.IsTurkishCitizen = isTurkish;
            person.IdentityNumber = identity;
            person.PhoneCountryCode = phone == null ? null : SelectedCountry.Code;
            person.Phone = phone;
            person.Email = email == "" ? null : email;
            person.IsActive = isActive;

            db.SaveChanges();
            _onDone();
        }
        catch (Exception)
        {
            ErrorMessage = "Kayıt sırasında bir hata oluştu. Veritabanı bağlantısını kontrol edin.";
        }
    }

    [RelayCommand]
    private void Cancel() => _onDone();
}
