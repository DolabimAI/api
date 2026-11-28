namespace DolApp.Application.UseCases.Comparisons.CompleteComparison;

/// complete cevabı: { "completed": true }. Sonuç değeri (KURAL_TEMIZ gibi) bilerek dönmez (yöntem gizliliği).

public class CompleteComparisonResponse
{
    public bool Completed { get; set; }
}