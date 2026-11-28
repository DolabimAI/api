using System.Text.Json.Serialization;
using MediatR;

namespace DolApp.Application.UseCases.Comparisons.SelectOutfit;

/// POST /api/comparisons/{comparisonId}/select isteği. Örnek gövde: { "side": "left" }
/// side, kullanıcının ekranda gördüğü taraftır ("left" ya da "right"); hangi yönteme denk geldiğini sunucu bulur.

public class SelectOutfitRequest : IRequest<SelectOutfitResponse>
{
    /// Adresten gelir (controller doldurur); gövdede okunmaz.
    [JsonIgnore]
    public long ComparisonId { get; set; }

    public string? Side { get; set; }
}