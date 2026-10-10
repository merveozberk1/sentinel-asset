using System;
using System.Collections.Generic;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using SentinelAsset.App.Models;

namespace SentinelAsset.App.ViewModels;

// Giriş yaptıktan sonra görünen ana ekran: sol menü + sağda seçilen sayfa.
public partial class ShellViewModel : ViewModelBase
{
    private readonly Action _onLogout;

    public User CurrentUser { get; }

    // Sol menüdeki sayfalar. Constructor içinde oluşturulur, çünkü Ayarlar sayfası giriş yapan kullanıcıyı bilmeli.
    public List<NavItem> MenuItems { get; }

    // Menüde seçili satır.
    [ObservableProperty]
    public partial NavItem? SelectedMenuItem { get; set; }

    // Sağ tarafta gösterilen sayfa.
    [ObservableProperty]
    public partial ViewModelBase? CurrentPage { get; set; }

    public ShellViewModel(User currentUser, Action onLogout)
    {
        CurrentUser = currentUser;
        _onLogout = onLogout;

        MenuItems = new List<NavItem>
        {
            new("Dashboard",         () => new DashboardViewModel()),
            new("Ekipmanlar",        () => new EquipmentPageViewModel()),
            new("Personeller",       () => new PersonnelPageViewModel()),
            new("Zimmet İşlemleri",  () => new AssignmentsViewModel()),
            new("Bakım / Arıza",     () => new MaintenanceViewModel()),
            new("Raporlar",          () => new ReportsViewModel()),
            new("Ayarlar",           () => new SettingsViewModel(CurrentUser)),
        };

        // Açılınca ilk menü (Dashboard) seçili olsun.
        SelectedMenuItem = MenuItems[0];
    }

    // Seçili menü değişince otomatik çalışır.
    partial void OnSelectedMenuItemChanged(NavItem? value)
    {
        CurrentPage = value?.CreatePage();
    }

    [RelayCommand]
    private void Logout()
    {
        _onLogout();
    }
}
