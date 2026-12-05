using DolApp.Application.Interfaces;
using DolApp.Application.Options;
using DolApp.Application.UseCases.Admin.Export;
using DolApp.Core.Entities;
using DolApp.Core.Errors;
using DolApp.Tests.Fakes;
using Microsoft.Extensions.Logging.Abstractions;

namespace DolApp.Tests.UseCases.Admin;

/// Dışa aktarma ucu (C10): anahtar tutmazsa 403 forbidden döner ve veritabanına hiç gidilmez.
/// Doğru anahtarla zip'in kurulması ExportArchiveBuilderTests'te, gerçek veritabanıyla 10.5'te Swagger'da denenir.

public class ExportHandlerTests
{
    private readonly CountingExportRepository _exportRepository = new();

    [Theory]
    [InlineData("", null)]                    // ayar boş, başlık yok
    [InlineData("", "herhangi")]              // ayar boş: uç kapalı
    [InlineData("dogru-anahtar", null)]       // başlık yok
    [InlineData("dogru-anahtar", "yanlis")]   // yanlış anahtar
    public async Task Handle_WhenKeyIsNotValid_Throws403_AndReadsNothing(string configuredKey, string? providedKey)
    {
        var handler = CreateHandler(configuredKey);

        var exception = await Assert.ThrowsAsync<AppException>(() =>
            handler.Handle(new ExportRequest { AdminKey = providedKey }, CancellationToken.None));

        Assert.Equal(403, exception.StatusCode);
        Assert.Equal(ErrorCodes.Forbidden, exception.Code);
        Assert.Equal(ErrorMessages.Forbidden, exception.Message);
        Assert.Equal(0, _exportRepository.CallCount);
    }

    private ExportHandler CreateHandler(string configuredKey) => new(
        _exportRepository,
        new FakeLookupRepository(),
        new AdminOptions { Key = configuredKey },
        new StudyOptions(),
        new FakeDateTimeProvider(),
        NullLogger<ExportHandler>.Instance);

    /// Her okuma çağrısını sayar; bu testlerde hiç çağrılmaması beklenir.
    private sealed class CountingExportRepository : IExportRepository
    {
        public int CallCount { get; private set; }

        private Task<T> Count<T>(T result)
        {
            CallCount++;
            return Task.FromResult(result);
        }

        public Task<List<User>> GetUsersAsync(CancellationToken cancellationToken) => Count(new List<User>());
        public Task<Dictionary<long, Guid>> GetWardrobeOwnersAsync(CancellationToken cancellationToken) => Count(new Dictionary<long, Guid>());
        public Task<List<ComparisonSession>> GetSessionsAsync(CancellationToken cancellationToken) => Count(new List<ComparisonSession>());
        public Task<List<Comparison>> GetComparisonsAsync(CancellationToken cancellationToken) => Count(new List<Comparison>());
        public Task<List<OutfitChange>> GetOutfitChangesAsync(CancellationToken cancellationToken) => Count(new List<OutfitChange>());
        public Task<List<Clothe>> GetClothesAsync(long draftStatusId, CancellationToken cancellationToken) => Count(new List<Clothe>());
        public Task<List<ModelPrediction>> GetModelPredictionsAsync(long draftStatusId, CancellationToken cancellationToken) => Count(new List<ModelPrediction>());
        public Task<List<LabelChange>> GetLabelChangesAsync(long draftStatusId, CancellationToken cancellationToken) => Count(new List<LabelChange>());
    }
}