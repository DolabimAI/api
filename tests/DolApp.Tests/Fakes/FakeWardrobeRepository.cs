using DolApp.Application.Interfaces;
using DolApp.Core.Entities;

namespace DolApp.Tests.Fakes;

/// IWardrobeRepository'nin test için sahte hali: dolap id'si testte ayarlanır. Kullanılmayan metot hata verir.

public class FakeWardrobeRepository : IWardrobeRepository
{
    public long? WardrobeId { get; set; } = 7;

    public Task<long?> GetWardrobeIdByUserIdAsync(Guid userId, CancellationToken cancellationToken)
    {
        return Task.FromResult(WardrobeId);
    }

    public Task<WardrobeSummary?> GetSummaryByUserIdAsync(Guid userId, CancellationToken cancellationToken)
    {
        throw new NotImplementedException("Bu testte kullanılmıyor.");
    }
}