using System;
using System.Collections.Generic;
using System.IO;
using Avalonia.Controls;
using Avalonia.Interactivity;
using Avalonia.Platform.Storage;
using SentinelAsset.App.ViewModels;

namespace SentinelAsset.App.Views;

public partial class EquipmentListView : UserControl
{
    public EquipmentListView()
    {
        InitializeComponent();
    }

    // "PNG olarak kaydet": QR görselini seçilen konuma yazar.
    private async void OnSaveQr(object? sender, RoutedEventArgs e)
    {
        if (DataContext is not EquipmentListViewModel vm || vm.QrRow == null || vm.QrPngBytes == null) return;

        var top = TopLevel.GetTopLevel(this);
        if (top == null) return;

        var file = await top.StorageProvider.SaveFilePickerAsync(new FilePickerSaveOptions
        {
            Title = "QR kodu PNG olarak kaydet",
            SuggestedFileName = $"QR_{vm.QrRow.Code}",
            DefaultExtension = "png",
            ShowOverwritePrompt = true,
            FileTypeChoices = new List<FilePickerFileType>
            {
                new("PNG Görseli") { Patterns = new[] { "*.png" } }
            }
        });

        if (file == null) return;   // Kullanıcı vazgeçti

        string? path = file.TryGetLocalPath();
        if (path == null)
        {
            vm.MessageText = "Seçilen konuma kaydedilemiyor.";
            return;
        }

        try
        {
            File.WriteAllBytes(path, vm.QrPngBytes);
            vm.MessageText = $"{vm.QrRow.Code} QR kodu kaydedildi: {path}";
        }
        catch (Exception ex)
        {
            vm.MessageText = $"QR kod kaydedilemedi: {ex.Message}";
        }
    }
}
