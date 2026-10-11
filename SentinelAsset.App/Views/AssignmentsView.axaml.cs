using System;
using Avalonia.Controls;
using Avalonia.Interactivity;
using SentinelAsset.App.Services;
using SentinelAsset.App.ViewModels;

namespace SentinelAsset.App.Views;

public partial class AssignmentsView : UserControl
{
    public AssignmentsView()
    {
        InitializeComponent();
    }

    // Satırdaki "Tutanak" butonu: o zimmetin tutanağını PDF olarak kaydeder.
    private async void OnTutanak(object? sender, RoutedEventArgs e)
    {
        if (sender is not Button { DataContext: AssignmentRow row } || DataContext is not AssignmentsViewModel vm) return;

        vm.ErrorMessage = "";
        vm.SuccessMessage = "";

        string? path = await FileDialogs.PickSavePathAsync(
            this, "Zimmet tutanağını kaydet", $"Zimmet_Tutanagi_{row.Code}", "pdf", "PDF Belgesi");
        if (path == null) return;   // Kullanıcı vazgeçti

        try
        {
            AssignmentReport.Create(path, new[] { row.Id });
            vm.SuccessMessage = $"Zimmet tutanağı kaydedildi: {path}";
        }
        catch (Exception ex)
        {
            vm.ErrorMessage = $"Tutanak oluşturulamadı: {ex.Message}";
        }
    }
}
