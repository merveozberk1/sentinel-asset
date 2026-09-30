using System.Collections.Generic;
using CommunityToolkit.Mvvm.ComponentModel;

namespace SentinelAsset.App.ViewModels;

public partial class MainViewModel : ViewModelBase
{
    // Sol menüdeki sayfalar. Şimdilik hepsi geçici sayfa, ilerleyen günlerde gerçekleriyle değişecek.
    public List<NavItem> MenuItems { get; } = new()
    {
        new NavItem("Dashboard",         () => new PlaceholderPageViewModel("Dashboard")),
        new NavItem("Ekipmanlar",        () => new PlaceholderPageViewModel("Ekipmanlar")),
        new NavItem("Personeller",       () => new PlaceholderPageViewModel("Personeller")),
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

    public MainViewModel()
    {
        // Uygulama açılınca ilk menü (Dashboard) seçili olsun.
        SelectedMenuItem = MenuItems[0];
    }

    // Seçili menü değişince otomatik çalışır (CommunityToolkit bunu bizim için bağlıyor).
    partial void OnSelectedMenuItemChanged(NavItem? value)
    {
        CurrentPage = value?.CreatePage();
    }
}
