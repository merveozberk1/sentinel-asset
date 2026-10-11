using System;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using SentinelAsset.App.Models;
using SentinelAsset.App.Services;

namespace SentinelAsset.App.ViewModels;

public partial class LoginViewModel : ViewModelBase
{
    // Şifre deneme koruması: 5 hatalı denemeden sonra 30 saniye beklenir.
    private const int MaxFailedAttempts = 5;
    private static readonly TimeSpan LockDuration = TimeSpan.FromSeconds(30);

    private readonly Action<User> _onLoginSuccess;
    private int _failedAttempts;
    private DateTime _lockedUntil = DateTime.MinValue;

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
        if (DateTime.Now < _lockedUntil)
        {
            int seconds = (int)Math.Ceiling((_lockedUntil - DateTime.Now).TotalSeconds);
            ErrorMessage = $"Çok fazla hatalı deneme. {seconds} saniye sonra tekrar deneyin.";
            return;
        }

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
                _failedAttempts++;
                Password = "";

                if (_failedAttempts >= MaxFailedAttempts)
                {
                    _failedAttempts = 0;
                    _lockedUntil = DateTime.Now + LockDuration;
                    ErrorMessage = $"Çok fazla hatalı deneme. {(int)LockDuration.TotalSeconds} saniye bekleyin.";
                }
                else
                {
                    ErrorMessage = "Kullanıcı adı veya şifre hatalı.";
                }
                return;
            }

            _failedAttempts = 0;
            ErrorMessage = "";
            _onLoginSuccess(user);
        }
        catch (Exception)
        {
            ErrorMessage = "Veritabanına bağlanılamadı. Docker'ın çalıştığını kontrol edin.";
        }
    }
}
