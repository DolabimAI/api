using DolApp.Application.Interfaces;
using DolApp.Application.Models;

namespace DolApp.Tests.Fakes;

/// IClothingAnalyzer'ın test için sahte hali: Python'a gitmez, testte verilen analizi döner.
/// (Adı Infrastructure'daki taklit analizle, FakeClothingAnalyzer, karışmasın diye "Stub".)

public class StubClothingAnalyzer : IClothingAnalyzer
{
    public ClothingAnalysis Analysis { get; set; } = new()
    {
        ImagePath = "kullanici/yeni.webp",
        SubtypeValue = "gomlek",
        SubtypeConfidence = 0.90m,
        ColorValue = "beyaz",
        ToneValue = "acik",
        IsPatterned = false,
        RawColor = "#ffffff",
    };

    public int CallCount { get; private set; }

    public Task<ClothingAnalysis> AnalyzeAsync(
        Stream imageStream, string fileName, string contentType, Guid userId, CancellationToken cancellationToken)
    {
        CallCount++;
        return Task.FromResult(Analysis);
    }

    public Task CheckHealthAsync(CancellationToken cancellationToken) => Task.CompletedTask;
}