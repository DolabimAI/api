using DolApp.Application.Interfaces;
using DolApp.Core.Entities;

namespace DolApp.Tests.Fakes;

/// IWardrobeRepository'nin test için sahte hali: dolap id'si ve dolap özeti testte ayarlanır.

public class FakeWardrobeRepository : IWardrobeRepository
{
    public long? WardrobeId { get; set; } = 7;

    public Task<long?> GetWardrobeIdByUserIdAsync(Guid userId, CancellationToken cancellationToken)
    {
        return Task.FromResult(WardrobeId);
    }

    /// Dolap durumu (C3'te approve ve silme cevabı için): bir üst parça.
    public WardrobeSummary Summary { get; set; } = new() { WardrobeId = 7, TotalCount = 1, TopCount = 1 };

    public Task<WardrobeSummary?> GetSummaryByUserIdAsync(Guid userId, CancellationToken cancellationToken)
    {
        return Task.FromResult<WardrobeSummary?>(Summary);
    }
}