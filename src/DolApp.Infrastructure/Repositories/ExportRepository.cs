using DolApp.Application.Interfaces;
using DolApp.Core.Entities;
using DolApp.Infrastructure.Data;
using Microsoft.EntityFrameworkCore;

namespace DolApp.Infrastructure.Repositories;

/// Dışa aktarmanın okumaları (C10). Ayrıntılar IExportRepository'de. Yalnızca okur.

public class ExportRepository : IExportRepository
{
    private readonly AppDbContext _dbContext;

    public ExportRepository(AppDbContext dbContext)
    {
        _dbContext = dbContext;
    }

    public async Task<List<User>> GetUsersAsync(CancellationToken cancellationToken)
    {
        // Ad ve soyad SELECT'e hiç girmez.
        return await _dbContext.Users
            .AsNoTracking()
            .OrderBy(user => user.Id)
            .Select(user => new User
            {
                Id = user.Id,
                Email = user.Email,
                BirthDate = user.BirthDate,
                IsDeleted = user.IsDeleted,
                CreatedAt = user.CreatedAt,
            })
            .ToListAsync(cancellationToken);
    }

    public async Task<Dictionary<long, Guid>> GetWardrobeOwnersAsync(CancellationToken cancellationToken)
    {
        return await _dbContext.Wardrobes
            .AsNoTracking()
            .ToDictionaryAsync(wardrobe => wardrobe.Id, wardrobe => wardrobe.UserId, cancellationToken);
    }

    public async Task<List<ComparisonSession>> GetSessionsAsync(CancellationToken cancellationToken)
    {
        return await _dbContext.ComparisonSessions
            .AsNoTracking()
            .OrderBy(session => session.Id)
            .ToListAsync(cancellationToken);
    }

    public async Task<List<Comparison>> GetComparisonsAsync(CancellationToken cancellationToken)
    {
        return await _dbContext.Comparisons
            .AsNoTracking()
            .OrderBy(comparison => comparison.Id)
            .ToListAsync(cancellationToken);
    }

    public async Task<List<OutfitChange>> GetOutfitChangesAsync(CancellationToken cancellationToken)
    {
        return await _dbContext.OutfitChanges
            .AsNoTracking()
            .OrderBy(outfitChange => outfitChange.Id)
            .ToListAsync(cancellationToken);
    }

    public async Task<List<Clothe>> GetClothesAsync(long draftStatusId, CancellationToken cancellationToken)
    {
        // image_path SELECT'e hiç girmez.
        return await _dbContext.Clothes
            .AsNoTracking()
            .Where(clothe => clothe.StatusId != draftStatusId)
            .OrderBy(clothe => clothe.Id)
            .Select(clothe => new Clothe
            {
                Id = clothe.Id,
                WardrobeId = clothe.WardrobeId,
                SubtypeId = clothe.SubtypeId,
                CategoryId = clothe.CategoryId,
                StyleIds = clothe.StyleIds,
                SeasonIds = clothe.SeasonIds,
                ThicknessId = clothe.ThicknessId,
                MinTemp = clothe.MinTemp,
                MaxTemp = clothe.MaxTemp,
                MainColorId = clothe.MainColorId,
                ToneId = clothe.ToneId,
                IsPatterned = clothe.IsPatterned,
                RawColor = clothe.RawColor,
                StatusId = clothe.StatusId,
                CreatedAt = clothe.CreatedAt,
                ApprovedAt = clothe.ApprovedAt,
                DeletedAt = clothe.DeletedAt,
                UpdatedAt = clothe.UpdatedAt,
            })
            .ToListAsync(cancellationToken);
    }

    public async Task<List<ModelPrediction>> GetModelPredictionsAsync(long draftStatusId, CancellationToken cancellationToken)
    {
        return await _dbContext.ModelPredictions
            .AsNoTracking()
            .Where(modelPrediction => modelPrediction.Clothing.StatusId != draftStatusId)
            .OrderBy(modelPrediction => modelPrediction.ClothingId)
            .ToListAsync(cancellationToken);
    }

    public async Task<List<LabelChange>> GetLabelChangesAsync(long draftStatusId, CancellationToken cancellationToken)
    {
        return await _dbContext.LabelChanges
            .AsNoTracking()
            .Where(labelChange => labelChange.Clothing.StatusId != draftStatusId)
            .OrderBy(labelChange => labelChange.Id)
            .ToListAsync(cancellationToken);
    }
}