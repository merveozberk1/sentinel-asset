using System;
using CommunityToolkit.Mvvm.ComponentModel;
using SentinelAsset.App.Data;
using SentinelAsset.App.Models;
using SentinelAsset.App.Services;

namespace SentinelAsset.App.ViewModels;

// Uygulamanın en üstü: şu an hangi ekranın açık olduğunu tutar (Login, ana ekran veya bağlantı hatası).
public partial class MainViewModel : ViewModelBase
{
    [ObservableProperty]
    public partial ViewModelBase? CurrentScreen { get; set; }

    public MainViewModel()
    {
        Start();
    }

    // Veritabanını hazırlayıp Login'i açar. Veritabanına ulaşılamazsa hata ekranı çıkar (Tekrar Dene bunu yeniden çağırır).
    private void Start()
    {
        try
        {
            DbSeeder.Initialize();
            CurrentScreen = new LoginViewModel(OnLoginSuccess);
        }
        catch (Exception ex)
        {
            CurrentScreen = new ConnectionErrorViewModel(Start, ex, fullScreen: true);
        }
    }

    // Giriş başarılı olunca ana ekrana geç.
    private void OnLoginSuccess(User user)
    {
        Session.CurrentUser = user;
        CurrentScreen = new ShellViewModel(user, OnLogout);
    }

    // Çıkış yapılınca tekrar Login ekranına dön.
    private void OnLogout()
    {
        Session.CurrentUser = null;
        CurrentScreen = new LoginViewModel(OnLoginSuccess);
    }
}
