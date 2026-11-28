using DolApp.Application.UseCases.Comparisons.Common;

namespace DolApp.Application.UseCases.Comparisons.RejectBoth;

/// reject-both sonucu. Uygulamaya iki biçimden biri gider (controller seçer; Sude'nin tipi:
/// RejectBothResponse = Comparison | { noMoreCandidates: true }):
///   - yeni kart varsa doğrudan kart (sessions cevabındaki "comparison" ile aynı biçim),
///   - aday kalmadıysa { "noMoreCandidates": true }.

public class RejectBothResponse
{
    public bool NoMoreCandidates { get; set; }

    /// NoMoreCandidates false ise yeni kart; true ise null.
    public ComparisonCard? Comparison { get; set; }
}