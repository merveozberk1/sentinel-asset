using System.Collections.Generic;
using System.Threading.Tasks;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Platform.Storage;

namespace SentinelAsset.App.Services;

public static class FileDialogs
{
    // "Nereye kaydedilsin?" penceresini açar. Kullanıcı vazgeçerse null döner.
    public static async Task<string?> PickSavePathAsync(
        Visual owner, string title, string suggestedName, string extension, string typeName)
    {
        var top = TopLevel.GetTopLevel(owner);
        if (top == null) return null;

        var file = await top.StorageProvider.SaveFilePickerAsync(new FilePickerSaveOptions
        {
            Title = title,
            SuggestedFileName = suggestedName,
            DefaultExtension = extension,
            ShowOverwritePrompt = true,
            FileTypeChoices = new List<FilePickerFileType>
            {
                new(typeName) { Patterns = new[] { $"*.{extension}" } }
            }
        });

        return file?.TryGetLocalPath();
    }
}
