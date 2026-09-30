namespace SentinelAsset.App.Models;

// Ekipmanın şu anki durumu
public enum EquipmentStatus
{
    Depoda,
    Zimmetli,
    Bakimda,
    Arizali
}

// Ekipmanın kurum için önemi
public enum Criticality
{
    Dusuk,
    Orta,
    Yuksek
}

// Kayıt bir bakım mı, arıza mı?
public enum MaintenanceType
{
    Bakim,
    Ariza
}

// Bakım/arıza kaydının durumu
public enum MaintenanceStatus
{
    Acik,
    Bakimda,
    Tamamlandi
}
