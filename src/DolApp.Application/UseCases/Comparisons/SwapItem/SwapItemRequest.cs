using System.Text.Json.Serialization;
using MediatR;

namespace DolApp.Application.UseCases.Comparisons.SwapItem;

/// POST /api/comparisons/{comparisonId}/swap isteği (C8; API belgesi bölüm 4). İki biçimi var:
///   ana parça:  { "categoryId": 1 }
///   aksesuar:   { "accessoryId": 40, "action": "change" }  ya da  { "accessoryId": 40, "action": "remove" }
/// Değer tipleri nullable: alan hiç gelmediyse validator required_fields verir.

public class SwapItemRequest : IRequest<SwapItemResponse>
{
    public const string ChangeAction = "change";
    public const string RemoveAction = "remove";

    /// Adresten gelir (controller doldurur); gövdede okunmaz.
    [JsonIgnore]
    public long ComparisonId { get; set; }

    /// Değişecek ana parçanın kategorisi (categories.id).
    public long? CategoryId { get; set; }

    /// Değişecek ya da kaldırılacak aksesuarın parça id'si.
    public long? AccessoryId { get; set; }

    /// Yalnızca accessoryId ile: "change" ya da "remove".
    public string? Action { get; set; }
}