using Avalonia.Media;
using SentinelAsset.App.Models;

namespace SentinelAsset.App.ViewModels;

// Ekipman durum etiketlerinin renkleri (açık zemin + koyu yazı). Liste ve kart aynı renkleri kullanır.
public static class StatusStyle
{
    public static IBrush Background(EquipmentStatus s) => Brush.Parse(s switch
    {
        EquipmentStatus.Zimmetli => "#DBEAFE",
        EquipmentStatus.Depoda   => "#DCFCE7",
        EquipmentStatus.Bakimda  => "#FEF3C7",
        _                        => "#FEE2E2",
    });

    public static IBrush Foreground(EquipmentStatus s) => Brush.Parse(s switch
    {
        EquipmentStatus.Zimmetli => "#1D4ED8",
        EquipmentStatus.Depoda   => "#15803D",
        EquipmentStatus.Bakimda  => "#B45309",
        _                        => "#B91C1C",
    });
}
