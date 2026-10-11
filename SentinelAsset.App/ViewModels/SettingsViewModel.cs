using System;
using System.Collections.Generic;
using System.Linq;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Microsoft.EntityFrameworkCore;
using Npgsql;
using SentinelAsset.App.Data;
using SentinelAsset.App.Models;
using SentinelAsset.App.Services;

namespace SentinelAsset.App.ViewModels;

// Kategori listesindeki satır
public record CategoryRow(int Id, string Name, int EquipmentCount)
{
    public string CountText => $"{EquipmentCount} ekipman";
}

public partial class SettingsViewModel : ViewModelBase
{
    private readonly User _user;

    // ---- Hesap bilgisi ----
    public string FullName { get; }
    public string Username { get; }

    // ---- Sistem bilgisi ----
    public string AppVersion => "1.0.0";
    public string Technologies => "C# · .NET 10 · Avalonia UI · Entity Framework Core · PostgreSQL";
    public string DatabaseText { get; private set; } = "-";
    public string DatabaseStatus { get; private set; } = "";
    public bool DatabaseOk { get; private set; }
    public List<ReportItem> Stats { get; private set; } = new();

    // ---- Şifre değiştirme ----
    [ObservableProperty] public partial string CurrentPassword { get; set; } = "";
    [ObservableProperty] public partial string NewPassword { get; set; } = "";
    [ObservableProperty] public partial string NewPasswordRepeat { get; set; } = "";
    [ObservableProperty] public partial string PasswordError { get; set; } = "";
    [ObservableProperty] public partial string PasswordSuccess { get; set; } = "";

    // ---- Veri yönetimi ----
    [ObservableProperty] public partial bool ConfirmingReset { get; set; }
    [ObservableProperty] public partial string ResetError { get; set; } = "";
    [ObservableProperty] public partial string ResetSuccess { get; set; } = "";

    // ---- Kategoriler ----
    [ObservableProperty] public partial List<CategoryRow> Categories { get; set; } = new();
    [ObservableProperty] public partial string NewCategoryName { get; set; } = "";
    [ObservableProperty] public partial string CategoryError { get; set; } = "";
    [ObservableProperty] public partial string CategorySuccess { get; set; } = "";
    [ObservableProperty] public partial CategoryRow? PendingDelete { get; set; }

    public SettingsViewModel(User user)
    {
        _user = user;
        FullName = user.FullName;
        Username = user.Username;

        LoadSystemInfo();
        LoadCategories();
    }

    // ---------------- SİSTEM BİLGİSİ ----------------
    private void LoadSystemInfo()
    {
        try
        {
            using var db = new AppDbContext();

            var conn = (NpgsqlConnection)db.Database.GetDbConnection();
            DatabaseText = $"{conn.Host}:{conn.Port} · {conn.Database}";
            DatabaseOk = db.Database.CanConnect();
            DatabaseStatus = DatabaseOk ? "Bağlı" : "Bağlanılamadı";

            if (!DatabaseOk) return;

            // Her biri bir COUNT(*) sorgusu
            Stats = new List<ReportItem>
            {
                new() { Label = "Toplam ekipman",           Value = db.Equipment.Count() },
                new() { Label = "Personel",                 Value = db.Personnel.Count() },
                new() { Label = "Aktif zimmet",             Value = db.Assignments.Count(a => a.ReturnDate == null) },
                new() { Label = "Toplam zimmet kaydı",      Value = db.Assignments.Count() },
                new() { Label = "Açık bakım / arıza kaydı", Value = db.MaintenanceRecords.Count(m => m.Status != MaintenanceStatus.Tamamlandi) },
            };
        }
        catch (Exception)
        {
            DatabaseOk = false;
            DatabaseStatus = "Bağlanılamadı";
        }
    }

    // ---------------- ŞİFRE DEĞİŞTİR ----------------
    [RelayCommand]
    private void ChangePassword()
    {
        PasswordError = "";
        PasswordSuccess = "";

        if (CurrentPassword == "" || NewPassword == "" || NewPasswordRepeat == "")
        {
            PasswordError = "Tüm şifre alanlarını doldurun.";
            return;
        }
        if (NewPassword.Length < AuthService.MinPasswordLength)
        {
            PasswordError = $"Yeni şifre en az {AuthService.MinPasswordLength} karakter olmalı.";
            return;
        }
        if (NewPassword != NewPasswordRepeat)
        {
            PasswordError = "Yeni şifre ile tekrarı aynı değil.";
            return;
        }
        if (NewPassword == CurrentPassword)
        {
            PasswordError = "Yeni şifre mevcut şifreden farklı olmalı.";
            return;
        }

        try
        {
            using var db = new AppDbContext();
            var user = db.Users.First(u => u.Id == _user.Id);

            // Mevcut şifre doğru mu? (Hash'ler karşılaştırılır, şifrenin kendisi saklanmaz.)
            if (!PasswordHasher.Verify(CurrentPassword, user.PasswordHash))
            {
                PasswordError = "Mevcut şifre hatalı.";
                return;
            }

            user.PasswordHash = PasswordHasher.Hash(NewPassword);   // UPDATE
            db.SaveChanges();

            CurrentPassword = "";
            NewPassword = "";
            NewPasswordRepeat = "";
            PasswordSuccess = "Şifreniz değiştirildi. Bir sonraki girişte yeni şifrenizi kullanın.";
        }
        catch (Exception)
        {
            PasswordError = "Şifre değiştirilirken bir hata oluştu. Veritabanı bağlantısını kontrol edin.";
        }
    }

    // ---------------- ÖRNEK VERİYİ SIFIRLA ----------------
    [RelayCommand]
    private void AskReset()
    {
        ResetError = "";
        ResetSuccess = "";
        ConfirmingReset = true;
    }

    [RelayCommand]
    private void CancelReset() => ConfirmingReset = false;

    [RelayCommand]
    private void ConfirmReset()
    {
        ConfirmingReset = false;

        try
        {
            DbSeeder.ResetDemoData();
            ResetSuccess = "Örnek veri yeniden yüklendi.";
            LoadSystemInfo();
            LoadCategories();
        }
        catch (Exception)
        {
            ResetError = "Sıfırlama sırasında bir hata oluştu. Hiçbir kayıt değiştirilmedi.";
        }
    }

    // ---------------- KATEGORİLER ----------------
    private void LoadCategories()
    {
        try
        {
            using var db = new AppDbContext();

            // SQL karşılığı: SELECT c."Id", c."Name", COUNT(e."Id") FROM "EquipmentCategories" c
            //                LEFT JOIN "Equipment" e ON e."CategoryId" = c."Id" GROUP BY c."Id", c."Name" ORDER BY c."Name"
            Categories = db.EquipmentCategories
                .OrderBy(c => c.Name)
                .Select(c => new CategoryRow(c.Id, c.Name, c.Equipment.Count))
                .ToList();
        }
        catch (Exception)
        {
            Categories = new();
        }
    }

    [RelayCommand]
    private void AddCategory()
    {
        CategoryError = "";
        CategorySuccess = "";
        PendingDelete = null;

        string name = TextFormat.Capitalize(NewCategoryName);
        if (name == "")
        {
            CategoryError = "Kategori adı boş bırakılamaz.";
            return;
        }

        try
        {
            using var db = new AppDbContext();

            if (db.EquipmentCategories.Any(c => c.Name.ToLower() == name.ToLower()))
            {
                CategoryError = $"\"{name}\" kategorisi zaten var.";
                return;
            }

            db.EquipmentCategories.Add(new EquipmentCategory { Name = name });   // INSERT
            db.SaveChanges();

            NewCategoryName = "";
            CategorySuccess = $"\"{name}\" kategorisi eklendi.";
            LoadCategories();
        }
        catch (Exception)
        {
            CategoryError = "Kategori eklenirken bir hata oluştu.";
        }
    }

    // "Sil" butonu: önce onay ister.
    [RelayCommand]
    private void DeleteCategory(CategoryRow row)
    {
        CategoryError = "";
        CategorySuccess = "";

        if (row.EquipmentCount > 0)
        {
            CategoryError = $"\"{row.Name}\" silinemedi: bu kategoride {row.EquipmentCount} ekipman var.";
            PendingDelete = null;
            return;
        }

        PendingDelete = row;
    }

    [RelayCommand]
    private void CancelDelete() => PendingDelete = null;

    [RelayCommand]
    private void ConfirmDelete()
    {
        if (PendingDelete == null) return;
        string name = PendingDelete.Name;

        try
        {
            using var db = new AppDbContext();
            var category = db.EquipmentCategories.FirstOrDefault(c => c.Id == PendingDelete.Id);

            if (category != null)
            {
                // Kural: Ekipmanı olan kategori silinemez (arada başka biri ekipman eklemiş olabilir).
                if (db.Equipment.Any(e => e.CategoryId == category.Id))
                {
                    CategoryError = $"\"{name}\" silinemedi: bu kategoride ekipman var.";
                    PendingDelete = null;
                    LoadCategories();
                    return;
                }

                db.EquipmentCategories.Remove(category);   // DELETE
                db.SaveChanges();
                CategorySuccess = $"\"{name}\" kategorisi silindi.";
            }
        }
        catch (Exception)
        {
            CategoryError = $"\"{name}\" silinirken bir hata oluştu.";
        }

        PendingDelete = null;
        LoadCategories();
    }
}
