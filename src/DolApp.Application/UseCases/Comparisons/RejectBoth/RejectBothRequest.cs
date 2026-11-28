using MediatR;

namespace DolApp.Application.UseCases.Comparisons.RejectBoth;

/// POST /api/comparisons/{comparisonId}/reject-both isteği ("İkisi de olmaz"). Gövdesiz; id adresten gelir.

public class RejectBothRequest : IRequest<RejectBothResponse>
{
    public long ComparisonId { get; set; }
}