using System;
using Avalonia.Controls;
using Avalonia.Interactivity;
using SentinelAsset.App.Services;
using SentinelAsset.App.ViewModels;

namespace SentinelAsset.App.Views;

public partial class PersonnelDetailView : UserControl
{
    public PersonnelDetailView()
    {
        InitializeComponent();
    }

    // "Zimmet Tutanağı (PDF)": personelin şu an üzerindeki tüm ekipmanları tek tutanakta toplar.
    private async void OnTutanak(object? sender, RoutedEventArgs e)
    {
        if (DataContext is not PersonnelDetailViewModel vm) return;

        vm.ExportSuccess = "";
        vm.ExportError = "";

        if (vm.CurrentAssignmentIds.Count == 0)
        {
            vm.ExportError = "Personelin üzerinde zimmetli ekipman yok.";
            return;
        }

        string? path = await FileDialogs.PickSavePathAsync(
            this, "Zimmet tutanağını kaydet", $"Zimmet_Tutanagi_{vm.FullName.Replace(' ', '_')}", "pdf", "PDF Belgesi");
        if (path == null) return;   // Kullanıcı vazgeçti

        try
        {
            AssignmentReport.Create(path, vm.CurrentAssignmentIds);
            vm.ExportSuccess = $"Zimmet tutanağı kaydedildi: {path}";
        }
        catch (Exception ex)
        {
            vm.ExportError = $"Tutanak oluşturulamadı: {ex.Message}";
        }
    }
}
