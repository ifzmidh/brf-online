using BrfOnline.Data;
using BrfOnline.Dtos;
using BrfOnline.Entities;
using BrfOnline.Validation;
using Microsoft.EntityFrameworkCore;
using RatePriorityEntity = BrfOnline.Entities.RatePriorities;

namespace BrfOnline.Services.RatePriorities;

/// <summary>
/// Service CRUD QuestionRatePriorities &amp; RatePriorities berbasis EF Core.
/// Menggunakan IDbContextFactory agar aman untuk operasi paralel di Blazor Interactive Server.
/// </summary>
public sealed class RatePrioritiesService(IDbContextFactory<AppDbContext> dbFactory) : IRatePrioritiesService
{
    private static readonly QuestionRatePriorityUpsertValidator QuestionValidator = new();
    private static readonly RatePriorityUpsertValidator RateValidator = new();

    #region Question Rate Priorities

    public async Task<ApiResult<PagedResult<QuestionRatePriorityDto>>> GetQuestionRatePrioritiesAsync(
        MasterDataQuery query,
        CancellationToken ct = default)
    {
        await using var db = await dbFactory.CreateDbContextAsync(ct);
        var q = db.QuestionRatePriorities.AsNoTracking();

        if (!string.IsNullOrWhiteSpace(query.Search))
        {
            var term = query.Search.Trim().ToLowerInvariant();
            q = q.Where(x => x.Question.ToLower().Contains(term));
        }

        if (query.IsActive.HasValue)
        {
            var active = query.IsActive.Value;
            q = q.Where(x => x.IsActive == active);
        }

        var projected = SelectQuestionDtos(
            q.OrderByDescending(x => x.PriorityPercentage).ThenBy(x => x.Question));

        return ApiResult<PagedResult<QuestionRatePriorityDto>>.Success(
            await ToPagedResultAsync(projected, query.Page, query.PageSize, ct));
    }

    public async Task<ApiResult<List<QuestionRatePriorityDto>>> GetActiveQuestionRatePrioritiesAsync(
        CancellationToken ct = default)
    {
        await using var db = await dbFactory.CreateDbContextAsync(ct);
        var items = await SelectQuestionDtos(
            db.QuestionRatePriorities
                .AsNoTracking()
                .Where(x => x.IsActive)
                .OrderByDescending(x => x.PriorityPercentage)
                .ThenBy(x => x.Question))
            .ToListAsync(ct);

        return ApiResult<List<QuestionRatePriorityDto>>.Success(items);
    }

    public async Task<ApiResult<QuestionRatePriorityDto>> GetQuestionRatePriorityByIdAsync(
        Guid id,
        CancellationToken ct = default)
    {
        await using var db = await dbFactory.CreateDbContextAsync(ct);
        var item = await SelectQuestionDtos(
            db.QuestionRatePriorities.AsNoTracking().Where(x => x.Id == id))
            .FirstOrDefaultAsync(ct);

        return item is null
            ? ApiResult<QuestionRatePriorityDto>.Failure(404, "Pertanyaan prioritas tidak ditemukan.")
            : ApiResult<QuestionRatePriorityDto>.Success(item);
    }

    public async Task<ApiResult<QuestionRatePriorityDto>> CreateQuestionRatePriorityAsync(
        QuestionRatePriorityUpsertRequest request,
        CancellationToken ct = default)
    {
        var validation = QuestionValidator.Validate(request);
        if (!validation.IsValid)
        {
            return ApiResult<QuestionRatePriorityDto>.Failure(
                422,
                "Validasi pertanyaan prioritas gagal.",
                ValidationHelpers.ToErrorDictionary(validation));
        }

        await using var db = await dbFactory.CreateDbContextAsync(ct);
        var questionText = request.Question.Trim();
        var normalized = questionText.ToLowerInvariant();
        if (await db.QuestionRatePriorities.AnyAsync(x => x.Question.ToLower() == normalized, ct))
        {
            return ApiResult<QuestionRatePriorityDto>.Failure(409, $"Pertanyaan \"{questionText}\" sudah ada.");
        }

        var now = DateTime.UtcNow;
        var entity = new QuestionRatePriorities
        {
            Id = Guid.NewGuid(),
            Question = questionText,
            PriorityPercentage = request.PriorityPercentage,
            IsActive = request.IsActive,
            CreatedAt = now,
            UpdatedAt = now
        };

        db.QuestionRatePriorities.Add(entity);
        await db.SaveChangesAsync(ct);

        return ApiResult<QuestionRatePriorityDto>.Success(MapQuestion(entity), 201);
    }

    public async Task<ApiResult<QuestionRatePriorityDto>> UpdateQuestionRatePriorityAsync(
        Guid id,
        QuestionRatePriorityUpsertRequest request,
        CancellationToken ct = default)
    {
        var validation = QuestionValidator.Validate(request);
        if (!validation.IsValid)
        {
            return ApiResult<QuestionRatePriorityDto>.Failure(
                422,
                "Validasi pertanyaan prioritas gagal.",
                ValidationHelpers.ToErrorDictionary(validation));
        }

        await using var db = await dbFactory.CreateDbContextAsync(ct);
        var entity = await db.QuestionRatePriorities.FirstOrDefaultAsync(x => x.Id == id, ct);
        if (entity is null)
        {
            return ApiResult<QuestionRatePriorityDto>.Failure(404, "Pertanyaan prioritas tidak ditemukan.");
        }

        var questionText = request.Question.Trim();
        var normalized = questionText.ToLowerInvariant();
        if (await db.QuestionRatePriorities.AnyAsync(x => x.Id != id && x.Question.ToLower() == normalized, ct))
        {
            return ApiResult<QuestionRatePriorityDto>.Failure(409, $"Pertanyaan \"{questionText}\" sudah ada.");
        }

        entity.Question = questionText;
        entity.PriorityPercentage = request.PriorityPercentage;
        entity.IsActive = request.IsActive;
        entity.UpdatedAt = DateTime.UtcNow;

        await db.SaveChangesAsync(ct);
        return ApiResult<QuestionRatePriorityDto>.Success(MapQuestion(entity));
    }

    public async Task<ApiResult<bool>> DeleteQuestionRatePriorityAsync(Guid id, CancellationToken ct = default)
    {
        await using var db = await dbFactory.CreateDbContextAsync(ct);
        var entity = await db.QuestionRatePriorities.FirstOrDefaultAsync(x => x.Id == id, ct);
        if (entity is null)
        {
            return ApiResult<bool>.Failure(404, "Pertanyaan prioritas tidak ditemukan.");
        }

        if (await db.RatePriorities.AnyAsync(x => x.QuestionRatePriorityId == id, ct))
        {
            return ApiResult<bool>.Failure(409, "Pertanyaan tidak dapat dihapus karena sudah digunakan pada penilaian BRF.");
        }

        db.QuestionRatePriorities.Remove(entity);
        await db.SaveChangesAsync(ct);
        return ApiResult<bool>.Success(true);
    }

    #endregion

    #region Rate Priorities

    public async Task<ApiResult<PagedResult<RatePriorityDto>>> GetRatePrioritiesAsync(
        RatePriorityListQuery query,
        CancellationToken ct = default)
    {
        await using var db = await dbFactory.CreateDbContextAsync(ct);
        var q = BuildRateQuery(db);

        if (query.BrfId.HasValue)
        {
            var brfId = query.BrfId.Value;
            q = q.Where(x => x.Rate.BrfId == brfId);
        }

        if (query.QuestionRatePriorityId.HasValue)
        {
            var questionId = query.QuestionRatePriorityId.Value;
            q = q.Where(x => x.Rate.QuestionRatePriorityId == questionId);
        }

        if (query.IsActive.HasValue)
        {
            var active = query.IsActive.Value;
            q = q.Where(x => x.Rate.IsActive == active);
        }

        var projected = SelectRateDtos(
            q.OrderByDescending(x => x.Rate.UpdatedAt).ThenByDescending(x => x.PriorityPercentage));

        return ApiResult<PagedResult<RatePriorityDto>>.Success(
            await ToPagedResultAsync(projected, query.Page, query.PageSize, ct));
    }

    public async Task<ApiResult<RatePriorityDto>> GetRatePriorityByIdAsync(Guid id, CancellationToken ct = default)
    {
        await using var db = await dbFactory.CreateDbContextAsync(ct);
        var item = await SelectRateDtos(BuildRateQuery(db).Where(x => x.Rate.Id == id))
            .FirstOrDefaultAsync(ct);

        return item is null
            ? ApiResult<RatePriorityDto>.Failure(404, "Data rate prioritas tidak ditemukan.")
            : ApiResult<RatePriorityDto>.Success(item);
    }

    public async Task<ApiResult<List<RatePriorityDto>>> GetRatePrioritiesByBrfAsync(
        Guid brfId,
        CancellationToken ct = default)
    {
        await using var db = await dbFactory.CreateDbContextAsync(ct);
        var items = await SelectRateDtos(
            BuildRateQuery(db)
                .Where(x => x.Rate.BrfId == brfId)
                .OrderByDescending(x => x.PriorityPercentage)
                .ThenBy(x => x.Question))
            .ToListAsync(ct);

        return ApiResult<List<RatePriorityDto>>.Success(items);
    }

    public async Task<ApiResult<RatePriorityDto>> UpsertRatePriorityAsync(
        RatePriorityUpsertRequest request,
        CancellationToken ct = default)
    {
        var validation = RateValidator.Validate(request);
        if (!validation.IsValid)
        {
            return ApiResult<RatePriorityDto>.Failure(
                422,
                "Validasi rate prioritas gagal.",
                ValidationHelpers.ToErrorDictionary(validation));
        }

        await using var db = await dbFactory.CreateDbContextAsync(ct);

        if (!await db.Brfs.AsNoTracking().AnyAsync(b => b.Id == request.BrfId, ct))
        {
            return ApiResult<RatePriorityDto>.Failure(422, "Dokumen BRF yang dipilih tidak ditemukan.");
        }

        var question = await db.QuestionRatePriorities
            .AsNoTracking()
            .FirstOrDefaultAsync(q => q.Id == request.QuestionRatePriorityId, ct);
        if (question is null)
        {
            return ApiResult<RatePriorityDto>.Failure(422, "Pertanyaan prioritas yang dipilih tidak ditemukan.");
        }

        var existing = await db.RatePriorities.FirstOrDefaultAsync(
            x => x.BrfId == request.BrfId && x.QuestionRatePriorityId == request.QuestionRatePriorityId,
            ct);

        var now = DateTime.UtcNow;
        if (existing is null)
        {
            var created = new RatePriorityEntity
            {
                Id = Guid.NewGuid(),
                BrfId = request.BrfId,
                QuestionRatePriorityId = request.QuestionRatePriorityId,
                Rate = request.Rate,
                IsActive = request.IsActive,
                CreatedAt = now,
                UpdatedAt = now
            };

            db.RatePriorities.Add(created);
            await db.SaveChangesAsync(ct);
            return ApiResult<RatePriorityDto>.Success(MapRate(created, question), 201);
        }

        existing.Rate = request.Rate;
        existing.IsActive = request.IsActive;
        existing.UpdatedAt = now;

        await db.SaveChangesAsync(ct);
        return ApiResult<RatePriorityDto>.Success(MapRate(existing, question));
    }

    public async Task<ApiResult<bool>> DeleteRatePriorityAsync(Guid id, CancellationToken ct = default)
    {
        await using var db = await dbFactory.CreateDbContextAsync(ct);
        var entity = await db.RatePriorities.FirstOrDefaultAsync(x => x.Id == id, ct);
        if (entity is null)
        {
            return ApiResult<bool>.Failure(404, "Data rate prioritas tidak ditemukan.");
        }

        db.RatePriorities.Remove(entity);
        await db.SaveChangesAsync(ct);
        return ApiResult<bool>.Success(true);
    }

    #endregion

    private static IQueryable<QuestionRatePriorityDto> SelectQuestionDtos(IQueryable<QuestionRatePriorities> query)
        => query.Select(x => new QuestionRatePriorityDto
        {
            Id = x.Id,
            Question = x.Question,
            PriorityPercentage = x.PriorityPercentage,
            IsActive = x.IsActive,
            CreatedAt = x.CreatedAt,
            UpdatedAt = x.UpdatedAt
        });

    private static IQueryable<RatePriorityDto> SelectRateDtos(IQueryable<RateProjectionSource> query)
        => query.Select(x => new RatePriorityDto
        {
            Id = x.Rate.Id,
            BrfId = x.Rate.BrfId,
            QuestionRatePriorityId = x.Rate.QuestionRatePriorityId,
            Question = x.Question,
            PriorityPercentage = x.PriorityPercentage,
            Rate = x.Rate.Rate,
            IsActive = x.Rate.IsActive,
            CreatedAt = x.Rate.CreatedAt,
            UpdatedAt = x.Rate.UpdatedAt
        });

    private static IQueryable<RateProjectionSource> BuildRateQuery(AppDbContext db)
    {
        return from rp in db.RatePriorities.AsNoTracking()
               join q in db.QuestionRatePriorities.AsNoTracking() on rp.QuestionRatePriorityId equals q.Id
               select new RateProjectionSource
               {
                   Rate = rp,
                   Question = q.Question,
                   PriorityPercentage = q.PriorityPercentage
               };
    }

    private static async Task<PagedResult<T>> ToPagedResultAsync<T>(
        IQueryable<T> query,
        int page,
        int pageSize,
        CancellationToken ct)
    {
        var safePage = Math.Max(1, page);
        var safeSize = Math.Clamp(pageSize, 1, 100);
        var total = await query.CountAsync(ct);
        var items = total == 0
            ? []
            : await query
                .Skip((safePage - 1) * safeSize)
                .Take(safeSize)
                .ToListAsync(ct);

        return new PagedResult<T>
        {
            Items = items,
            TotalCount = total,
            Page = safePage,
            PageSize = safeSize
        };
    }

    private static QuestionRatePriorityDto MapQuestion(QuestionRatePriorities q) => new()
    {
        Id = q.Id,
        Question = q.Question,
        PriorityPercentage = q.PriorityPercentage,
        IsActive = q.IsActive,
        CreatedAt = q.CreatedAt,
        UpdatedAt = q.UpdatedAt
    };

    private static RatePriorityDto MapRate(RatePriorityEntity rp, QuestionRatePriorities question) => new()
    {
        Id = rp.Id,
        BrfId = rp.BrfId,
        QuestionRatePriorityId = rp.QuestionRatePriorityId,
        Question = question.Question,
        PriorityPercentage = question.PriorityPercentage,
        Rate = rp.Rate,
        IsActive = rp.IsActive,
        CreatedAt = rp.CreatedAt,
        UpdatedAt = rp.UpdatedAt
    };

    private sealed class RateProjectionSource
    {
        public RatePriorityEntity Rate { get; init; } = default!;
        public string Question { get; init; } = string.Empty;
        public int PriorityPercentage { get; init; }
    }
}
