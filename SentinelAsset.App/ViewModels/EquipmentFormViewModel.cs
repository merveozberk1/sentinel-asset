using System;
using System.Collections.Generic;
using System.Linq;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using SentinelAsset.App.Data;
using SentinelAsset.App.Models;
using SentinelAsset.App.Services;

namespace SentinelAsset.App.ViewModels;

public record CriticalityOption(Criticality Value, string Text);

// Yeni ekipman ekleme ve mevcut ekipmanı düzenleme formu
public partial class EquipmentFormViewModel : ViewModelBase
{
    private readonly int? _id;          // null = yeni ekipman
    private readonly Action _onDone;    // Kaydet veya İptal sonrası listeye dön

    public string Title { get; }
    public bool IsNew => _id == null;

    public List<CategoryOption> Categories { get; }
    public List<CriticalityOption> CriticalityOptions { get; }

    [ObservableProperty] public partial string Code { get; set; } = "";
    [ObservableProperty] public partial string Name { get; set; } = "";
    [ObservableProperty] public partial string Brand { get; set; } = "";
    [ObservableProperty] public partial string Model { get; set; } = "";
    [ObservableProperty] public partial string SerialNumber { get; set; } = "";
    [ObservableProperty] public partial CategoryOption? SelectedCategory { get; set; }
    [ObservableProperty] public partial CriticalityOption SelectedCriticality { get; set; }
    [ObservableProperty] public partial string StatusText { get; set; } = EnumText.Of(EquipmentStatus.Depoda);
    [ObservableProperty] public partial string ErrorMessage { get; set; } = "";

    public EquipmentFormViewModel(int? id, Action onDone)
    {
        _id = id;
        _onDone = onDone;
        Title = id == null ? "Yeni Ekipman" : "Ekipmanı Düzenle";

        CriticalityOptions = Enum.GetValues<Criticality>()
            .Select(c => new CriticalityOption(c, EnumText.Of(c))).ToList();
        SelectedCriticality = CriticalityOptions.First(o => o.Value == Criticality.Orta);

        using var db = new AppDbContext();

        Categories = db.EquipmentCategories.OrderBy(c => c.Name)
            .Select(c => new CategoryOption(c.Id, c.Name)).ToList();

        if (id == null)
        {
            // Yeni ekipman: bir sonraki kodu öner (EQ-0031 gibi)
            int max = db.Equipment.Select(e => e.Code).ToList()
                .Select(c => int.TryParse(c.Replace("EQ-", ""), out int n) ? n : 0)
                .DefaultIfEmpty(0).Max();
            Code = $"EQ-{max + 1:0000}";
        }
        else
        {
            // Düzenleme: mevcut bilgileri forma doldur
            var eq = db.Equipment.First(e => e.Id == id);
            Code = eq.Code;
            Name = eq.Name;
            Brand = eq.Brand ?? "";
            Model = eq.Model ?? "";
            SerialNumber = eq.SerialNumber;
            StatusText = EnumText.Of(eq.Status);
            SelectedCategory = Categories.First(c => c.Id == eq.CategoryId);
            SelectedCriticality = CriticalityOptions.First(o => o.Value == eq.Criticality);
        }
    }

    [RelayCommand]
    private void Save()
    {
        string code = Code.Trim().ToUpperInvariant();                 // eq-0031 -> EQ-0031
        string name = TextFormat.Capitalize(Name);                    // dayanıklı laptop -> Dayanıklı Laptop
        string brand = TextFormat.Capitalize(Brand);
        string serial = SerialNumber.Trim();

        // --- Doğrulama ---
        if (code == "" || name == "" || serial == "")
        {
            ErrorMessage = "Kod, ekipman adı ve seri numarası boş bırakılamaz.";
            return;
        }
        if (SelectedCategory?.Id == null)
        {
            ErrorMessage = "Lütfen bir kategori seçin.";
            return;
        }

        try
        {
            using var db = new AppDbContext();
            int selfId = _id ?? 0;

            // Aynı kod veya seri numarası başka ekipmanda var mı?
            if (db.Equipment.Any(e => e.Code == code && e.Id != selfId))
            {
                ErrorMessage = $"{code} kodu başka bir ekipmanda kullanılıyor.";
                return;
            }
            if (db.Equipment.Any(e => e.SerialNumber == serial && e.Id != selfId))
            {
                ErrorMessage = "Bu seri numarası başka bir ekipmanda kayıtlı.";
                return;
            }

            Equipment eq;
            if (_id == null)
            {
                eq = new Equipment { Status = EquipmentStatus.Depoda };   // INSERT
                db.Equipment.Add(eq);
            }
            else
            {
                eq = db.Equipment.First(e => e.Id == _id);                // UPDATE
            }

            eq.Code = code;
            eq.Name = name;
            eq.Brand = brand == "" ? null : brand;
            eq.Model = Model.Trim() == "" ? null : Model.Trim();
            eq.SerialNumber = serial;
            eq.CategoryId = SelectedCategory.Id.Value;
            eq.Criticality = SelectedCriticality.Value;

            db.SaveChanges();
            _onDone();
        }
        catch (Exception)
        {
            ErrorMessage = "Kayıt sırasında bir hata oluştu. Veritabanı bağlantısını kontrol edin.";
        }
    }

    [RelayCommand]
    private void Cancel()
    {
        _onDone();
    }
}
