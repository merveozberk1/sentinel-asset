using System;
using Avalonia.Media;
using CommunityToolkit.Mvvm.Input;
using SentinelAsset.App.Services;

namespace SentinelAsset.App.ViewModels;

// Veritabanına bağlanılamayınca gösterilen hata ekranı. Hem açılışta (tam ekran) hem sayfa yüklenirken kullanılır.
public partial class ConnectionErrorViewModel : ViewModelBase
{
    private readonly Action _retry;

    public string Title { get; }
    public string Detail { get; }
    public string Target => AppConfig.DatabaseTarget;
    public IBrush PageBackground { get; }

    public ConnectionErrorViewModel(Action retry, Exception error, bool fullScreen)
    {
        _retry = retry;
        Title = fullScreen ? "Veritabanına bağlanılamadı" : "Sayfa yüklenemedi";

        // Teknik ayrıntının sadece ilk satırı: ekranı uzun hata metinleriyle doldurmayalım
        string message = error.GetBaseException().Message;
        Detail = message.Split('\n')[0].Trim();

        // Tam ekranda Login'in koyu zemini, uygulama içinde sayfa zemini
        PageBackground = Brush.Parse(fullScreen ? "#1E293B" : "#F1F5F9");
    }

    [RelayCommand]
    private void Retry() => _retry();
}
