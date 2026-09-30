using System.Collections.Generic;

namespace SentinelAsset.App.Models;

// Ekipman kategorisi: Bilgisayar, Telsiz, Kamera... (EquipmentCategories tablosu)
public class EquipmentCategory
{
    public int Id { get; set; }
    public string Name { get; set; } = "";

    public List<Equipment> Equipment { get; set; } = new();
}
