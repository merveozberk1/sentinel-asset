using CommunityToolkit.Mvvm.ComponentModel;

namespace SentinelAsset.App.ViewModels;

// Ekipmanlar sayfasının kabuğu: ya liste ya da form gösterir.
public partial class EquipmentPageViewModel : ViewModelBase
{
    [ObservableProperty]
    public partial ViewModelBase Current { get; set; }

    public EquipmentPageViewModel()
    {
        Current = CreateList();
    }

    private EquipmentListViewModel CreateList()
        => new(onNew: () => ShowForm(null), onEdit: id => ShowForm(id));

    // id boşsa yeni ekipman, doluysa o ekipmanı düzenle
    private void ShowForm(int? id)
    {
        Current = new EquipmentFormViewModel(id, onDone: () => Current = CreateList());
    }
}
