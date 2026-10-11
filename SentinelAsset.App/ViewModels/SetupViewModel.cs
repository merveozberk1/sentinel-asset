using System;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using SentinelAsset.App.Services;

namespace SentinelAsset.App.ViewModels;

// İlk kurulum: sistemde hiç kullanıcı yokken yönetici hesabını oluşturur.
// Böylece kodda hiçbir varsayılan şifre bulunmaz; şifreyi kurulumu yapan kişi belirler.
public partial class SetupViewModel : ViewModelBase
{
    private readonly Action _onDone;

    [ObservableProperty] public partial string FullName { get; set; } = "Sistem Yöneticisi";
    [ObservableProperty] public partial string Username { get; set; } = "admin";
    [ObservableProperty] public partial string Password { get; set; } = "";
    [ObservableProperty] public partial string PasswordRepeat { get; set; } = "";
    [ObservableProperty] public partial string ErrorMessage { get; set; } = "";

    public string PasswordHint => $"En az {AuthService.MinPasswordLength} karakter";

    public SetupViewModel(Action onDone)
    {
        _onDone = onDone;
    }

    [RelayCommand]
    private void Create()
    {
        if (Password != PasswordRepeat)
        {
            ErrorMessage = "Şifre ile tekrarı aynı değil.";
            return;
        }

        try
        {
            string? error = AuthService.CreateFirstUser(Username, FullName, Password);
            if (error != null)
            {
                ErrorMessage = error;
                return;
            }

            Password = "";
            PasswordRepeat = "";
            _onDone();   // Login ekranına geç
        }
        catch (Exception)
        {
            ErrorMessage = "Hesap oluşturulurken bir hata oluştu. Veritabanı bağlantısını kontrol edin.";
        }
    }
}
