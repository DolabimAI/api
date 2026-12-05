using System.Text.Json.Serialization;

namespace DolApp.Application.UseCases.Comparisons.SwapItem;

/// Değiştirmenin cevabı (200). Üç biçimden biri (API belgesi bölüm 4, A9):
///   yeni parça:          { "newItem": { "id": 1295, "imageUrl": "https://..." } }
///   uygun parça yok:     { "newItem": null, "noAlternative": true }   (hiçbir şey yazılmadı)
///   aksesuar kaldırıldı: { "newItem": null }
/// Yöntem bilgisi bilerek yoktur.

public class SwapItemResponse
{
    public SwapNewItem? NewItem { get; set; }

    /// Yalnızca uygun parça kalmadığında true; diğer iki biçimde JSON'a hiç yazılmaz.
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public bool? NoAlternative { get; set; }
}

/// Kombine giren yeni parça. Görsel bağlantısı 1 saat geçerli; görseli olmayan parçada null.

public class SwapNewItem
{
    public long Id { get; set; }
    public string? ImageUrl { get; set; }
}