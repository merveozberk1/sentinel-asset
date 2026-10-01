using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using Avalonia.Controls;
using Avalonia.Interactivity;
using Avalonia.Platform.Storage;
using SentinelAsset.App.Services;
using SentinelAsset.App.ViewModels;

namespace SentinelAsset.App.Views;

public partial class ReportsView : UserControl
{
    public ReportsView()
    {
        InitializeComponent();

        // Bakım/arıza sorgusunun metni tek yerde (ViewModel'de) durur, burada ekrana yazılır.
        FaultSqlText.Text = ReportsViewModel.FaultSql;
    }

    private async void OnExportExcel(object? sender, RoutedEventArgs e)
    {
        await Export(
            title: "Excel olarak kaydet",
            extension: "xlsx",
            typeName: "Excel Çalışma Kitabı",
            write: ReportExporter.ExportExcel);
    }

    private async void OnExportPdf(object? sender, RoutedEventArgs e)
    {
        await Export(
            title: "PDF olarak kaydet",
            extension: "pdf",
            typeName: "PDF Belgesi",
            write: ReportExporter.ExportPdf);
    }

    // Ortak akış: "Nereye kaydedilsin?" penceresini aç, dosyayı yaz, sonucu mesaj olarak göster.
    private async Task Export(string title, string extension, string typeName, Action<string, ReportsViewModel> write)
    {
        if (DataContext is not ReportsViewModel vm) return;

        vm.ExportSuccess = "";
        vm.ExportError = "";

        var top = TopLevel.GetTopLevel(this);
        if (top == null) return;

        var file = await top.StorageProvider.SaveFilePickerAsync(new FilePickerSaveOptions
        {
            Title = title,
            SuggestedFileName = $"SentinelAsset_Raporlar_{DateTime.Now:yyyyMMdd}",
            DefaultExtension = extension,
            ShowOverwritePrompt = true,
            FileTypeChoices = new List<FilePickerFileType>
            {
                new(typeName) { Patterns = new[] { $"*.{extension}" } }
            }
        });

        if (file == null) return;   // Kullanıcı vazgeçti

        string? path = file.TryGetLocalPath();
        if (path == null)
        {
            vm.ExportError = "Seçilen konuma kaydedilemiyor.";
            return;
        }

        try
        {
            write(path, vm);
            vm.ExportSuccess = $"Rapor kaydedildi: {path}";
        }
        catch (Exception ex)
        {
            vm.ExportError = $"Rapor kaydedilemedi: {ex.Message}";
        }
    }
}
