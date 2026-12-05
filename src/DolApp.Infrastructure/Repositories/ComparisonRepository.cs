using DolApp.Application.Interfaces;
using DolApp.Core.Entities;
using DolApp.Infrastructure.Data;
using Microsoft.EntityFrameworkCore;
using Npgsql;

namespace DolApp.Infrastructure.Repositories;

/// Karşılaştırma oturumları ve kartları. Ayrıntılar IComparisonRepository'de.

public class ComparisonRepository : IComparisonRepository
{
    private readonly AppDbContext _dbContext;

    public ComparisonRepository(AppDbContext dbContext)
    {
        _dbContext = dbContext;
    }

    public async Task<List<Comparison>> GetPendingAsync(Guid userId, long pendingResultId, CancellationToken cancellationToken)
    {
        // Takipli: sonuç değiştirilip SaveChangesAsync ile yazılacak.
        return await _dbContext.Comparisons
            .Where(comparison => comparison.Session.UserId == userId && comparison.ResultId == pendingResultId)
            .ToListAsync(cancellationToken);
    }

    public async Task<List<Comparison>> GetLearningHistoryAsync(
        Guid userId, List<long> learningResultIds, CancellationToken cancellationToken)
    {
        // Yalnızca okunacağı için takipsiz. completed_at'i boş karar sözleşmeye göre gönderilemez, alınmaz.
        return await _dbContext.Comparisons
            .AsNoTracking()
            .Include(comparison => comparison.Session)
            .Where(comparison => comparison.Session.UserId == userId
                && learningResultIds.Contains(comparison.ResultId)
                && comparison.CompletedAt != null)
            .OrderBy(comparison => comparison.CompletedAt)
            .ThenBy(comparison => comparison.Id)
            .ToListAsync(cancellationToken);
    }

    public void AddSession(ComparisonSession session)
    {
        // Oturumun Comparisons listesindeki kartlar da eklenir; EF önce oturumu yazar, kartlara session_id'yi kendisi verir.
        _dbContext.ComparisonSessions.Add(session);
    }

    public async Task<Comparison?> GetForUserAsync(long comparisonId, Guid userId, CancellationToken cancellationToken)
    {
        // Oturum koşulu sahipliği sağlar: başkasının kartı "yok" gibi görünür.
        return await _dbContext.Comparisons
            .AsNoTracking()
            .Include(comparison => comparison.Session)
            .FirstOrDefaultAsync(
                comparison => comparison.Id == comparisonId && comparison.Session.UserId == userId, cancellationToken);
    }

    public async Task<List<Comparison>> GetBySessionAsync(long sessionId, CancellationToken cancellationToken)
    {
        return await _dbContext.Comparisons
            .AsNoTracking()
            .Where(comparison => comparison.SessionId == sessionId)
            .OrderBy(comparison => comparison.SequenceNo)
            .ToListAsync(cancellationToken);
    }

    public async Task<bool> TrySelectAsync(
        long comparisonId, long pendingResultId, long selectedResultId, DateTime selectedAtUtc,
        CancellationToken cancellationToken)
    {
        // UPDATE ... WHERE id = @id AND result_id = @bekliyor: ikinci istek satırı BEKLIYOR bulamaz, 0 döner.
        var updatedRows = await _dbContext.Comparisons
            .Where(comparison => comparison.Id == comparisonId && comparison.ResultId == pendingResultId)
            .ExecuteUpdateAsync(setters => setters
                .SetProperty(comparison => comparison.ResultId, selectedResultId)
                .SetProperty(comparison => comparison.SelectedAt, selectedAtUtc),
                cancellationToken);

        return updatedRows == 1;
    }

    public async Task<bool> TryRejectBothAsync(
        long comparisonId, long pendingResultId, long neitherResultId, DateTime completedAtUtc,
        Comparison? nextComparison, CancellationToken cancellationToken)
    {
        // Eski kartın HICBIRI olması ve yeni kartın eklenmesi tek işlem: ya ikisi ya hiçbiri.
        await using var transaction = await _dbContext.Database.BeginTransactionAsync(cancellationToken);

        var updatedRows = await _dbContext.Comparisons
            .Where(comparison => comparison.Id == comparisonId && comparison.ResultId == pendingResultId)
            .ExecuteUpdateAsync(setters => setters
                .SetProperty(comparison => comparison.ResultId, neitherResultId)
                .SetProperty(comparison => comparison.CompletedAt, completedAtUtc),
                cancellationToken);

        if (updatedRows != 1)
        {
            await transaction.RollbackAsync(cancellationToken);
            return false;
        }

        if (nextComparison is not null)
        {
            _dbContext.Comparisons.Add(nextComparison);
            try
            {
                await _dbContext.SaveChangesAsync(cancellationToken);
            }
            catch (DbUpdateException exception) when (IsUniqueViolation(exception))
            {
                // (session_id, sequence_no) tekil kuralı: aynı sıra no'lu kart başka bir istekte yazılmış.
                await transaction.RollbackAsync(cancellationToken);
                _dbContext.Entry(nextComparison).State = EntityState.Detached;
                return false;
            }
        }

        await transaction.CommitAsync(cancellationToken);
        return true;
    }

    public async Task<List<OutfitChange>> GetOutfitChangesAsync(long comparisonId, CancellationToken cancellationToken)
    {
        return await _dbContext.OutfitChanges
            .AsNoTracking()
            .Where(outfitChange => outfitChange.ComparisonId == comparisonId)
            .OrderBy(outfitChange => outfitChange.OrderNo)
            .ToListAsync(cancellationToken);
    }

    public async Task<bool> TryAddOutfitChangeAsync(
        OutfitChange outfitChange, long expectedResultId, CancellationToken cancellationToken)
    {
        await using var transaction = await _dbContext.Database.BeginTransactionAsync(cancellationToken);

        // UPDATE ... SET result_id = result_id WHERE id = @id AND result_id = @beklenen: sonucu değiştirmez. Kart hâlâ
        // aynı durumdaysa satırı işlem bitene kadar kilitler; bu arada gelen son karar (C7) kilidin açılmasını bekler.
        // Kart sonuçlanmışsa 0 satır döner.
        var lockedRows = await _dbContext.Comparisons
            .Where(comparison => comparison.Id == outfitChange.ComparisonId && comparison.ResultId == expectedResultId)
            .ExecuteUpdateAsync(setters => setters
                .SetProperty(comparison => comparison.ResultId, comparison => comparison.ResultId),
                cancellationToken);

        if (lockedRows != 1)
        {
            await transaction.RollbackAsync(cancellationToken);
            return false;
        }

        _dbContext.OutfitChanges.Add(outfitChange);
        try
        {
            await _dbContext.SaveChangesAsync(cancellationToken);
        }
        catch (DbUpdateException exception) when (IsUniqueViolation(exception))
        {
            // (comparison_id, order_no) tekil kuralı: aynı sıra no'lu değişiklik başka bir istekte yazılmış.
            await transaction.RollbackAsync(cancellationToken);
            _dbContext.Entry(outfitChange).State = EntityState.Detached;
            return false;
        }

        await transaction.CommitAsync(cancellationToken);
        return true;
    }

    public async Task<bool> TryCompleteAsync(
        long comparisonId, long currentResultId, long finalResultId, List<long> finalOutfit, DateTime completedAtUtc,
        CancellationToken cancellationToken)
    {
        // "Yalnızca sonuç hâlâ okuduğumuz gibiyse" tek UPDATE komutu: ikinci istek güncelleyecek satır bulamaz.
        var updatedRows = await _dbContext.Comparisons
            .Where(comparison => comparison.Id == comparisonId && comparison.ResultId == currentResultId)
            .ExecuteUpdateAsync(setters => setters
                .SetProperty(comparison => comparison.ResultId, finalResultId)
                .SetProperty(comparison => comparison.FinalOutfit, finalOutfit)
                .SetProperty(comparison => comparison.CompletedAt, completedAtUtc),
                cancellationToken);
        return updatedRows == 1;
    }

    private static bool IsUniqueViolation(DbUpdateException exception) =>
        exception.InnerException is PostgresException { SqlState: PostgresErrorCodes.UniqueViolation };

    public async Task SaveChangesAsync(CancellationToken cancellationToken)
    {
        await _dbContext.SaveChangesAsync(cancellationToken);
    }
}