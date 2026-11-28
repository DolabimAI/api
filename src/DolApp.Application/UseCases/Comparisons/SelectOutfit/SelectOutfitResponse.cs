using DolApp.Application.UseCases.Comparisons.Common;

namespace DolApp.Application.UseCases.Comparisons.SelectOutfit;

/// Seçilen kombin: son karar ekranında (Giyerim / Değiştiririm / Giymem) gösterilir.
/// Yöntem bilgisi (kural / öğrenen) bilerek yoktur.

public class SelectOutfitResponse
{
    public long ComparisonId { get; set; }

    /// Seçilen kartın ana parçaları.
    public List<OutfitCardItem> Outfit { get; set; } = new();

    /// Karttaki aksesuarlar (aksesuar istenmediyse ya da gelmediyse boş).
    public List<AccessoryCardItem> Accessories { get; set; } = new();
}