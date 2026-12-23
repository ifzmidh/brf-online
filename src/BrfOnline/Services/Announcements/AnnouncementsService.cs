using BrfOnline.Data;
using BrfOnline.Dtos;
using BrfOnline.Entities;
using BrfOnline.Services.MasterData;
using BrfOnline.Validation;
using Microsoft.EntityFrameworkCore;

namespace BrfOnline.Services.Announcements;

/// <summary>
/// Service CRUD Papan Pengumuman berbasis EF Core.
/// </summary>
public sealed class AnnouncementsService(IDbContextFactory<AppDbContext> dbFactory) : IAnnouncementsService
{
    private static readonly AnnouncementUpsertValidator Validator = new();

    public async Task<ApiResult<PagedResult<AnnouncementDto>>> GetAnnouncementsAsync(
        AnnouncementQuery query,
        CancellationToken ct = default)
    {
        await using var db = await dbFactory.CreateDbContextAsync(ct);
        var now = DateTime.UtcNow;
        var q = db.Announcements.AsNoTracking();

        if (!string.IsNullOrWhiteSpace(query.Search))
        {
            var term = query.Search.Trim().ToLowerInvariant();
            q = q.Where(a =>
                a.Title.ToLower().Contains(term) ||
                a.ContentMarkdown.ToLower().Contains(term) ||
                a.CreatedBy.ToLower().Contains(term));
        }

        if (!string.IsNullOrWhiteSpace(query.Category))
        {
            var cat = query.Category.Trim();
            q = q.Where(a => a.Category == cat);
        }

        if (query.IsPublished.HasValue)
        {
            var published = query.IsPublished.Value;
            q = q.Where(a => a.IsPublished == published);
        }

        if (query.IsPinned.HasValue)
        {
            var pinned = query.IsPinned.Value;
            q = q.Where(a => a.IsPinned == pinned);
        }

        if (query.OnlyActive)
        {
            q = q.Where(a => a.IsPublished && (!a.ExpiresAt.HasValue || a.ExpiresAt.Value > now));
        }

        var ordered = q
            .OrderByDescending(a => a.IsPinned)
            .ThenByDescending(a => a.PublishedAt ?? a.CreatedAt)
            .ThenByDescending(a => a.CreatedAt);

        return ApiResult<PagedResult<AnnouncementDto>>.Success(
            await MasterDataQueryHelper.ToPagedResultAsync(SelectDtos(ordered), query.Page, query.PageSize, ct));
    }

    public async Task<ApiResult<List<AnnouncementDto>>> GetActiveAnnouncementsAsync(
        int take = 5,
        CancellationToken ct = default)
    {
        await using var db = await dbFactory.CreateDbContextAsync(ct);
        var now = DateTime.UtcNow;
        var safeTake = Math.Clamp(take, 1, 20);

        var items = await SelectDtos(
            db.Announcements
                .AsNoTracking()
                .Where(a => a.IsPublished && (!a.ExpiresAt.HasValue || a.ExpiresAt.Value > now))
                .OrderByDescending(a => a.IsPinned)
                .ThenByDescending(a => a.PublishedAt ?? a.CreatedAt)
                .ThenByDescending(a => a.CreatedAt)
                .Take(safeTake))
            .ToListAsync(ct);

        return ApiResult<List<AnnouncementDto>>.Success(items);
    }

    public async Task<ApiResult<AnnouncementDto>> GetAnnouncementByIdAsync(Guid id, CancellationToken ct = default)
    {
        await using var db = await dbFactory.CreateDbContextAsync(ct);
        var item = await SelectDtos(db.Announcements.AsNoTracking().Where(a => a.Id == id))
            .FirstOrDefaultAsync(ct);

        return item is null
            ? ApiResult<AnnouncementDto>.Failure(404, "Pengumuman tidak ditemukan.")
            : ApiResult<AnnouncementDto>.Success(item);
    }

    public async Task<ApiResult<AnnouncementDto>> CreateAnnouncementAsync(
        AnnouncementUpsertRequest request,
        string actorName,
        CancellationToken ct = default)
    {
        var validation = Validator.Validate(request);
        if (!validation.IsValid)
        {
            return ApiResult<AnnouncementDto>.Failure(
                422,
                "Validasi pengumuman gagal.",
                ValidationHelpers.ToErrorDictionary(validation));
        }

        await using var db = await dbFactory.CreateDbContextAsync(ct);
        var now = DateTime.UtcNow;
        var entity = new Announcement
        {
            Id = Guid.NewGuid(),
            Title = request.Title.Trim(),
            ContentMarkdown = request.ContentMarkdown.Trim(),
            Category = NormalizeCategory(request.Category),
            IsPinned = request.IsPinned,
            IsPublished = request.IsPublished,
            PublishedAt = request.IsPublished ? now : null,
            ExpiresAt = request.ExpiresAt,
            CreatedBy = string.IsNullOrWhiteSpace(actorName) ? "System" : actorName.Trim(),
            CreatedAt = now,
            UpdatedAt = now
        };

        db.Announcements.Add(entity);
        await db.SaveChangesAsync(ct);

        return ApiResult<AnnouncementDto>.Success(MapDto(entity), 201);
    }

    public async Task<ApiResult<AnnouncementDto>> UpdateAnnouncementAsync(
        Guid id,
        AnnouncementUpsertRequest request,
        CancellationToken ct = default)
    {
        var validation = Validator.Validate(request);
        if (!validation.IsValid)
        {
            return ApiResult<AnnouncementDto>.Failure(
                422,
                "Validasi pengumuman gagal.",
                ValidationHelpers.ToErrorDictionary(validation));
        }

        await using var db = await dbFactory.CreateDbContextAsync(ct);
        var entity = await db.Announcements.FirstOrDefaultAsync(a => a.Id == id, ct);
        if (entity is null)
        {
            return ApiResult<AnnouncementDto>.Failure(404, "Pengumuman tidak ditemukan.");
        }

        var now = DateTime.UtcNow;
        entity.Title = request.Title.Trim();
        entity.ContentMarkdown = request.ContentMarkdown.Trim();
        entity.Category = NormalizeCategory(request.Category);
        entity.IsPinned = request.IsPinned;
        if (!entity.IsPublished && request.IsPublished && !entity.PublishedAt.HasValue)
        {
            entity.PublishedAt = now;
        }
        entity.IsPublished = request.IsPublished;
        entity.ExpiresAt = request.ExpiresAt;
        entity.UpdatedAt = now;

        await db.SaveChangesAsync(ct);
        return ApiResult<AnnouncementDto>.Success(MapDto(entity));
    }

    public async Task<ApiResult<AnnouncementDto>> TogglePinAsync(Guid id, CancellationToken ct = default)
    {
        await using var db = await dbFactory.CreateDbContextAsync(ct);
        var entity = await db.Announcements.FirstOrDefaultAsync(a => a.Id == id, ct);
        if (entity is null)
        {
            return ApiResult<AnnouncementDto>.Failure(404, "Pengumuman tidak ditemukan.");
        }

        entity.IsPinned = !entity.IsPinned;
        entity.UpdatedAt = DateTime.UtcNow;
        await db.SaveChangesAsync(ct);

        return ApiResult<AnnouncementDto>.Success(MapDto(entity));
    }

    public async Task<ApiResult<bool>> DeleteAnnouncementAsync(Guid id, CancellationToken ct = default)
    {
        await using var db = await dbFactory.CreateDbContextAsync(ct);
        var entity = await db.Announcements.FirstOrDefaultAsync(a => a.Id == id, ct);
        if (entity is null)
        {
            return ApiResult<bool>.Failure(404, "Pengumuman tidak ditemukan.");
        }

        db.Announcements.Remove(entity);
        await db.SaveChangesAsync(ct);
        return ApiResult<bool>.Success(true);
    }

    private static IQueryable<AnnouncementDto> SelectDtos(IQueryable<Announcement> query)
        => query.Select(a => new AnnouncementDto
        {
            Id = a.Id,
            Title = a.Title,
            ContentMarkdown = a.ContentMarkdown,
            Category = a.Category,
            IsPinned = a.IsPinned,
            IsPublished = a.IsPublished,
            PublishedAt = a.PublishedAt,
            ExpiresAt = a.ExpiresAt,
            CreatedBy = a.CreatedBy,
            CreatedAt = a.CreatedAt,
            UpdatedAt = a.UpdatedAt
        });

    private static AnnouncementDto MapDto(Announcement a) => new()
    {
        Id = a.Id,
        Title = a.Title,
        ContentMarkdown = a.ContentMarkdown,
        Category = a.Category,
        IsPinned = a.IsPinned,
        IsPublished = a.IsPublished,
        PublishedAt = a.PublishedAt,
        ExpiresAt = a.ExpiresAt,
        CreatedBy = a.CreatedBy,
        CreatedAt = a.CreatedAt,
        UpdatedAt = a.UpdatedAt
    };

    private static string NormalizeCategory(string category)
    {
        var matched = AnnouncementCategories.All
            .FirstOrDefault(c => c.Equals(category.Trim(), StringComparison.OrdinalIgnoreCase));
        return matched ?? "Info";
    }
}
