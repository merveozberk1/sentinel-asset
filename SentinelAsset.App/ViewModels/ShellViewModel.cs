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

    // Sol menüdeki sayfalar. Şimdilik hepsi geçici sayfa, ilerleyen günlerde gerçekleriyle değişecek.
    public List<NavItem> MenuItems { get; } = new()
    {
        new NavItem("Dashboard",         () => new DashboardViewModel()),
        new NavItem("Ekipmanlar",        () => new EquipmentPageViewModel()),
        new NavItem("Personeller",       () => new PersonnelPageViewModel()),
        new NavItem("Zimmet İşlemleri",  () => new PlaceholderPageViewModel("Zimmet İşlemleri")),
        new NavItem("Bakım / Arıza",     () => new PlaceholderPageViewModel("Bakım / Arıza")),
        new NavItem("Raporlar",          () => new PlaceholderPageViewModel("Raporlar")),
        new NavItem("Ayarlar",           () => new PlaceholderPageViewModel("Ayarlar")),
    };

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
