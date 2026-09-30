namespace SentinelAsset.App.ViewModels;

// Gerçek sayfalar yazılana kadar kullanılan geçici sayfa.
public class PlaceholderPageViewModel : ViewModelBase
{
    public string Title { get; }

    public PlaceholderPageViewModel(string title)
    {
        Title = title;
    }
}
