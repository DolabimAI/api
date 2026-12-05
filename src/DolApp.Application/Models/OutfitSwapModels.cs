namespace DolApp.Application.Models;

// /swap isteğinin ve cevabının sınıfları (A3 sözleşmesi, contracts/python-api.md §7).
// İstek sınıfları JSON'a olduğu gibi çevrilir (camelCase). Python bilinmeyen alanı ve yanlış türü reddeder (422),
// bu yüzden isteğe sözleşmede olmayan bir özellik EKLENMEZ. Bağlam, parça nesnesi ve geçmiş /recommend ile aynı
// sınıflardır (OutfitRecommendationModels.cs); burada yalnızca /swap'a özgü olanlar var.

public class OutfitSwapRequest
{
    public Guid UserId { get; set; }

    /// kural, ogrenen ya da ortak_kural (methods.value). Ana parçada seçilen kartın yöntemi, tek kartta kural;
    /// aksesuarda ortak_kural.
    public string Method { get; set; } = string.Empty;

    /// Oturumun bağlamı (comparison_sessions'tan; hava yeniden çekilmez).
    public RecommendationContext Context { get; set; } = new();

    /// Kombinin o anki hâli: kartın kombini ve aksesuarları, bu kartın outfit_changes satırları uygulanmış.
    public SwapCurrentOutfit CurrentOutfit { get; set; } = new();

    /// Değişecek ana parçanın kategorisi (categories.value: ust, alt, tek_parca, dis, ayakkabi).
    /// Aksesuar değişiminde null gider.
    public string? TargetCategory { get; set; }

    /// Değişecek aksesuarın id'si. Ana parça değişiminde null gider.
    public long? TargetAccessoryId { get; set; }

    /// Aday olmayacak parçalar: şu anki parça ve bu kartta daha önce değiştirilmiş parçalar (outfit_changes.old_item_id).
    public List<long> ExcludedItemIds { get; set; } = new();

    /// Kullanıcının onaylı bütün parçaları, aksesuarlar dahil.
    public List<RecommendationItem> Wardrobe { get; set; } = new();

    /// Yalnızca ogrenen'de /recommend'deki geçmiş; diğer yöntemlerde boş liste (Python dolu geçmişi reddeder).
    public List<RecommendationHistoryEntry> History { get; set; } = new();
}

/// Kombinin o anki hâli (§7, currentOutfit).

public class SwapCurrentOutfit
{
    /// Kombinde tek parça varsa "tek_parca", yoksa "ust_alt". C# hesaplar.
    public string Template { get; set; } = string.Empty;

    /// Ana parçalar (dış giyim dahil, aksesuar hariç).
    public List<long> ItemIds { get; set; } = new();

    public List<long> AccessoryIds { get; set; } = new();
}

/// /swap cevabı (C#'ın kullandığı hâli). JSON'a çevrilmez; Python'un cevabını istemci okur ve buna doldurur.

public class OutfitSwapResult
{
    /// false ise Python "no_alternative" dedi (hata değil); NewItemId null'dır ve C# hiçbir şey yazmaz.
    public bool HasAlternative { get; set; }

    /// Önerilen yeni parça → outfit_changes.new_item_id.
    public long? NewItemId { get; set; }
}