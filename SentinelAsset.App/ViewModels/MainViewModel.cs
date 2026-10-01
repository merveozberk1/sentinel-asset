using CommunityToolkit.Mvvm.ComponentModel;
using SentinelAsset.App.Models;

namespace SentinelAsset.App.ViewModels;

// Uygulamanın en üstü: şu an hangi ekranın açık olduğunu tutar (Login veya ana ekran).
public partial class MainViewModel : ViewModelBase
{
    [ObservableProperty]
    public partial ViewModelBase CurrentScreen { get; set; }

    public MainViewModel()
    {
        CurrentScreen = new LoginViewModel(OnLoginSuccess);
    }

    // Giriş başarılı olunca ana ekrana geç.
    private void OnLoginSuccess(User user)
    {
        CurrentScreen = new ShellViewModel(user, OnLogout);
    }

    // Çıkış yapılınca tekrar Login ekranına dön.
    private void OnLogout()
    {
        CurrentScreen = new LoginViewModel(OnLoginSuccess);
    }
}
