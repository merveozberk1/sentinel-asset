namespace SentinelAsset.App.Models;

// Enum değerlerini ekranda görünecek Türkçe metne çevirir (Bakimda -> "Bakımda").
public static class EnumText
{
    public static string Of(EquipmentStatus s) => s switch
    {
        EquipmentStatus.Depoda   => "Depoda",
        EquipmentStatus.Zimmetli => "Zimmetli",
        EquipmentStatus.Bakimda  => "Bakımda",
        EquipmentStatus.Arizali  => "Arızalı",
        _ => s.ToString()
    };

    public static string Of(Criticality c) => c switch
    {
        Criticality.Dusuk  => "Düşük",
        Criticality.Orta   => "Orta",
        Criticality.Yuksek => "Yüksek",
        _ => c.ToString()
    };

    public static string Of(MaintenanceType t) => t switch
    {
        MaintenanceType.Bakim => "Bakım",
        MaintenanceType.Ariza => "Arıza",
        _ => t.ToString()
    };

    public static string Of(MaintenanceStatus s) => s switch
    {
        MaintenanceStatus.Acik       => "Açık",
        MaintenanceStatus.Bakimda    => "Bakımda",
        MaintenanceStatus.Tamamlandi => "Tamamlandı",
        _ => s.ToString()
    };
}
