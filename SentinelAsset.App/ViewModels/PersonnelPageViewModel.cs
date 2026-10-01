using CommunityToolkit.Mvvm.ComponentModel;

namespace SentinelAsset.App.ViewModels;

// Personeller sayfasının kabuğu: liste, form veya detay gösterir.
public partial class PersonnelPageViewModel : ViewModelBase
{
    [ObservableProperty]
    public partial ViewModelBase Current { get; set; }

    public PersonnelPageViewModel()
    {
        Current = CreateList();
    }

    private PersonnelListViewModel CreateList()
        => new(onNew: () => ShowForm(null), onEdit: id => ShowForm(id), onDetail: id => ShowDetail(id));

    private void ShowForm(int? id)
    {
        Current = new PersonnelFormViewModel(id, onDone: () => Current = CreateList());
    }

    private void ShowDetail(int id)
    {
        Current = new PersonnelDetailViewModel(id, onBack: () => Current = CreateList(), onEdit: editId => ShowForm(editId));
    }
}
