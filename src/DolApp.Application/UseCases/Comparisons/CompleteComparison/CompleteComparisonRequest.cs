using System.Text.Json.Serialization;
using MediatR;

namespace DolApp.Application.UseCases.Comparisons.CompleteComparison;

/// POST /api/comparisons/{comparisonId}/complete isteği (son karar). Örnek gövde: { "decision": "liked" }
/// decision: "liked" (Beğendim) ya da "not_liked" (Yine de olmadı).

public class CompleteComparisonRequest : IRequest<CompleteComparisonResponse>
{
    /// Adresten gelir (controller doldurur); gövdede okunmaz.
    [JsonIgnore]
    public long ComparisonId { get; set; }

    public string? Decision { get; set; }
}