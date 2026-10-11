using SentinelAsset.App.Models;
using SentinelAsset.App.Services;
using SentinelAsset.App.ViewModels;

namespace SentinelAsset.Tests;

// Bakım / arıza yaşam döngüsü ve ekipman durumunun otomatik değişmesi
public class MaintenanceFlowTests : DatabaseTestBase
{
    private static MaintenanceViewModel NewRecord(string code, MaintenanceType type, string description)
    {
        var vm = new MaintenanceViewModel();
        vm.SelectedEquipment = vm.EquipmentChoices.First(c => c.Display.StartsWith(code));
        vm.SelectedType = vm.TypeOptions.First(t => t.Value == type);
        vm.Description = description;
        vm.SaveCommand.Execute(null);
        return vm;
    }

    private static void Complete(MaintenanceViewModel vm, string code)
    {
        vm.SelectedFilter = vm.Filters.First(f => f.Key == "open");
        vm.CompleteCommand.Execute(vm.Rows.First(r => r.Code == code));
        vm.CompleteDateInput = DateTimeOffset.Now;
        vm.ConfirmCompleteCommand.Execute(null);
    }

    [Fact]
    public void Ariza_bakima_alinir_ve_tamamlaninca_depoya_doner()
    {
        var vm = NewRecord("EQ-0018", MaintenanceType.Ariza, "Ekran çatlak");
        Assert.Equal(EquipmentStatus.Arizali, StatusOf("EQ-0018"));
        Assert.DoesNotContain(vm.EquipmentChoices, c => c.Display.StartsWith("EQ-0018"));   // Açık kaydı olan ekipman formda çıkmaz

        vm.SelectedFilter = vm.Filters.First(f => f.Key == "open");
        vm.StartMaintenanceCommand.Execute(vm.Rows.First(r => r.Code == "EQ-0018"));
        Assert.Equal(EquipmentStatus.Bakimda, StatusOf("EQ-0018"));

        Complete(vm, "EQ-0018");
        Assert.Equal(EquipmentStatus.Depoda, StatusOf("EQ-0018"));
    }

    [Fact]
    public void Bakimdaki_ekipman_zimmet_formunda_gorunmez()
    {
        NewRecord("EQ-0018", MaintenanceType.Bakim, "Periyodik bakım");
        var zimmetler = new AssignmentsViewModel();
        Assert.DoesNotContain(zimmetler.AvailableEquipment, c => c.Display.StartsWith("EQ-0018"));
    }

    [Fact]
    public void Zimmetli_ekipman_bakima_alinip_iade_edilirse_bakimda_kalir_sonra_depoya_doner()
    {
        NewRecord("EQ-0001", MaintenanceType.Bakim, "Periyodik bakım");
        Assert.Equal(EquipmentStatus.Bakimda, StatusOf("EQ-0001"));

        var iade = AssignmentService.Return(OpenAssignmentId("EQ-0001"), Today);
        Assert.True(iade.Ok, iade.Message);
        Assert.Equal(EquipmentStatus.Bakimda, StatusOf("EQ-0001"));   // Durum bozulmaz

        var vm = new MaintenanceViewModel();
        Complete(vm, "EQ-0001");
        Assert.Equal(EquipmentStatus.Depoda, StatusOf("EQ-0001"));    // Zimmeti kalmadığı için Depoda
    }

    [Fact]
    public void Zimmetli_ekipman_bakimdan_donunce_tekrar_zimmetli_olur()
    {
        var vm = NewRecord("EQ-0001", MaintenanceType.Bakim, "Periyodik bakım");
        Complete(vm, "EQ-0001");
        Assert.Equal(EquipmentStatus.Zimmetli, StatusOf("EQ-0001"));   // Zimmeti hâlâ açık
    }
}
