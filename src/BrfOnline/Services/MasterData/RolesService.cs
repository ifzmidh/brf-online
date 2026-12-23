using BrfOnline.Data;
using BrfOnline.Dtos;
using BrfOnline.Entities;
using BrfOnline.Validation;
using Microsoft.EntityFrameworkCore;

namespace BrfOnline.Services.MasterData;

/// <summary>
/// Service CRUD Master Data Roles berbasis EF Core.
/// </summary>
public sealed class RolesService(IDbContextFactory<AppDbContext> dbFactory) : IRolesService
{
    private static readonly RoleUpsertValidator RoleValidator = new();

    public async Task<ApiResult<PagedResult<RoleDto>>> GetRolesAsync(MasterDataQuery query, CancellationToken ct = default)
    {
        await using var db = await dbFactory.CreateDbContextAsync(ct);
        var q = db.Roles.AsNoTracking();

        if (!string.IsNullOrWhiteSpace(query.Search))
        {
            var term = query.Search.Trim().ToLowerInvariant();
            q = q.Where(r =>
                r.Code.ToLower().Contains(term) ||
                r.Name.ToLower().Contains(term) ||
                (r.Description != null && r.Description.ToLower().Contains(term)));
        }

        if (query.IsActive.HasValue)
        {
            var active = query.IsActive.Value;
            q = q.Where(r => r.IsActive == active);
        }

        var projected = SelectDtos(q.OrderBy(r => r.Code));

        return ApiResult<PagedResult<RoleDto>>.Success(
            await MasterDataQueryHelper.ToPagedResultAsync(projected, query.Page, query.PageSize, ct));
    }

    public async Task<ApiResult<List<RoleDto>>> GetActiveRolesAsync(CancellationToken ct = default)
    {
        await using var db = await dbFactory.CreateDbContextAsync(ct);
        var items = await SelectDtos(
            db.Roles.AsNoTracking().Where(r => r.IsActive).OrderBy(r => r.Name))
            .ToListAsync(ct);

        return ApiResult<List<RoleDto>>.Success(items);
    }

    public async Task<ApiResult<RoleDto>> GetRoleByIdAsync(Guid id, CancellationToken ct = default)
    {
        await using var db = await dbFactory.CreateDbContextAsync(ct);
        var role = await SelectDtos(db.Roles.AsNoTracking().Where(r => r.Id == id))
            .FirstOrDefaultAsync(ct);

        return role is null
            ? ApiResult<RoleDto>.Failure(404, "Role tidak ditemukan.")
            : ApiResult<RoleDto>.Success(role);
    }

    public async Task<ApiResult<RoleDto>> CreateRoleAsync(RoleUpsertRequest request, CancellationToken ct = default)
    {
        var validation = RoleValidator.Validate(request);
        if (!validation.IsValid)
        {
            return ApiResult<RoleDto>.Failure(422, "Validasi role gagal.", ValidationHelpers.ToErrorDictionary(validation));
        }

        await using var db = await dbFactory.CreateDbContextAsync(ct);
        var code = MasterDataQueryHelper.NormalizeCode(request.Code);
        if (await db.Roles.AnyAsync(r => r.Code == code, ct))
        {
            return ApiResult<RoleDto>.Failure(409, $"Kode role \"{code}\" sudah digunakan.");
        }

        var now = DateTime.UtcNow;
        var entity = new Roles
        {
            Id = Guid.NewGuid(),
            Code = code,
            Name = request.Name.Trim(),
            Description = MasterDataQueryHelper.TrimOrNull(request.Description),
            IsActive = request.IsActive,
            CreatedAt = now,
            UpdatedAt = now
        };

        db.Roles.Add(entity);
        await db.SaveChangesAsync(ct);

        return ApiResult<RoleDto>.Success(MapRole(entity), 201);
    }

    public async Task<ApiResult<RoleDto>> UpdateRoleAsync(Guid id, RoleUpsertRequest request, CancellationToken ct = default)
    {
        var validation = RoleValidator.Validate(request);
        if (!validation.IsValid)
        {
            return ApiResult<RoleDto>.Failure(422, "Validasi role gagal.", ValidationHelpers.ToErrorDictionary(validation));
        }

        await using var db = await dbFactory.CreateDbContextAsync(ct);
        var entity = await db.Roles.FirstOrDefaultAsync(r => r.Id == id, ct);
        if (entity is null)
        {
            return ApiResult<RoleDto>.Failure(404, "Role tidak ditemukan.");
        }

        var code = MasterDataQueryHelper.NormalizeCode(request.Code);
        if (await db.Roles.AnyAsync(r => r.Id != id && r.Code == code, ct))
        {
            return ApiResult<RoleDto>.Failure(409, $"Kode role \"{code}\" sudah digunakan.");
        }

        entity.Code = code;
        entity.Name = request.Name.Trim();
        entity.Description = MasterDataQueryHelper.TrimOrNull(request.Description);
        entity.IsActive = request.IsActive;
        entity.UpdatedAt = DateTime.UtcNow;

        await db.SaveChangesAsync(ct);
        return ApiResult<RoleDto>.Success(MapRole(entity));
    }

    public async Task<ApiResult<bool>> DeleteRoleAsync(Guid id, CancellationToken ct = default)
    {
        await using var db = await dbFactory.CreateDbContextAsync(ct);
        var entity = await db.Roles.FirstOrDefaultAsync(r => r.Id == id, ct);
        if (entity is null)
        {
            return ApiResult<bool>.Failure(404, "Role tidak ditemukan.");
        }

        if (await db.Users.AnyAsync(u => u.RoleId == id, ct))
        {
            return ApiResult<bool>.Failure(409, "Role masih digunakan oleh pengguna dan tidak dapat dihapus.");
        }

        db.Roles.Remove(entity);
        await db.SaveChangesAsync(ct);
        return ApiResult<bool>.Success(true);
    }

    private static IQueryable<RoleDto> SelectDtos(IQueryable<Roles> query)
        => query.Select(r => new RoleDto
        {
            Id = r.Id,
            Code = r.Code,
            Name = r.Name,
            Description = r.Description,
            IsActive = r.IsActive,
            CreatedAt = r.CreatedAt,
            UpdatedAt = r.UpdatedAt
        });

    private static RoleDto MapRole(Roles r) => new()
    {
        Id = r.Id,
        Code = r.Code,
        Name = r.Name,
        Description = r.Description,
        IsActive = r.IsActive,
        CreatedAt = r.CreatedAt,
        UpdatedAt = r.UpdatedAt
    };
}
