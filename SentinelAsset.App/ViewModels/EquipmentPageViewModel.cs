using CommunityToolkit.Mvvm.ComponentModel;

namespace SentinelAsset.App.ViewModels;

// Ekipmanlar sayfasının kabuğu: liste, form veya ekipman kartı gösterir.
public partial class EquipmentPageViewModel : ViewModelBase
{
    [ObservableProperty]
    public partial ViewModelBase Current { get; set; }

    public EquipmentPageViewModel()
    {
        Current = CreateList();
    }

    private EquipmentListViewModel CreateList()
        => new(onNew: () => ShowForm(null), onEdit: id => ShowForm(id), onDetail: id => ShowDetail(id));

    // id boşsa yeni ekipman, doluysa o ekipmanı düzenle
    private void ShowForm(int? id)
    {
        Current = new EquipmentFormViewModel(id, onDone: () => Current = CreateList());
    }

    // Ekipman kartı. İşlem yapılınca (zimmet/iade) kart mesajla birlikte yeniden açılır.
    private void ShowDetail(int id, string? successMessage = null)
    {
        Current = new EquipmentDetailViewModel(
            id,
            onBack: () => Current = CreateList(),
            onEdit: editId => ShowForm(editId),
            onChanged: message => ShowDetail(id, message),
            successMessage: successMessage);
    }
}
