using System;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using SentinelAsset.App.Models;
using SentinelAsset.App.Services;

namespace SentinelAsset.App.ViewModels;

public partial class LoginViewModel : ViewModelBase
{
    private readonly Action<User> _onLoginSuccess;

    [ObservableProperty]
    public partial string Username { get; set; } = "";

    [ObservableProperty]
    public partial string Password { get; set; } = "";

    // Boş değilse ekranda kırmızı hata olarak görünür.
    [ObservableProperty]
    public partial string ErrorMessage { get; set; } = "";

    public LoginViewModel(Action<User> onLoginSuccess)
    {
        _onLoginSuccess = onLoginSuccess;
    }

    // "Giriş Yap" butonu bunu çalıştırır (LoginCommand otomatik oluşur).
    [RelayCommand]
    private void Login()
    {
        if (string.IsNullOrWhiteSpace(Username) || string.IsNullOrWhiteSpace(Password))
        {
            ErrorMessage = "Kullanıcı adı ve şifre boş bırakılamaz.";
            return;
        }

        try
        {
            var user = AuthService.Authenticate(Username.Trim(), Password);

            if (user == null)
            {
                ErrorMessage = "Kullanıcı adı veya şifre hatalı.";
                return;
            }

            ErrorMessage = "";
            _onLoginSuccess(user);
        }
        catch (Exception)
        {
            ErrorMessage = "Veritabanına bağlanılamadı. Docker'ın çalıştığını kontrol edin.";
        }
    }
}
