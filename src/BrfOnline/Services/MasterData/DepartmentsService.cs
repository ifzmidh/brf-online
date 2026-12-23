using BrfOnline.Data;
using BrfOnline.Dtos;
using BrfOnline.Entities;
using BrfOnline.Validation;
using Microsoft.EntityFrameworkCore;

namespace BrfOnline.Services.MasterData;

/// <summary>
/// Service CRUD Master Data Departements berbasis EF Core.
/// </summary>
public sealed class DepartmentsService(IDbContextFactory<AppDbContext> dbFactory) : IDepartmentsService
{
    private static readonly DepartmentUpsertValidator DepartmentValidator = new();

    public async Task<ApiResult<PagedResult<DepartmentDto>>> GetDepartmentsAsync(MasterDataQuery query, CancellationToken ct = default)
    {
        await using var db = await dbFactory.CreateDbContextAsync(ct);
        var q = db.Departements.AsNoTracking();

        if (!string.IsNullOrWhiteSpace(query.Search))
        {
            var term = query.Search.Trim().ToLowerInvariant();
            q = q.Where(d =>
                d.Code.ToLower().Contains(term) ||
                d.Name.ToLower().Contains(term) ||
                (d.Description != null && d.Description.ToLower().Contains(term)));
        }

        if (query.IsActive.HasValue)
        {
            var active = query.IsActive.Value;
            q = q.Where(d => d.IsActive == active);
        }

        var projected = SelectDtos(q.OrderBy(d => d.Code));

        return ApiResult<PagedResult<DepartmentDto>>.Success(
            await MasterDataQueryHelper.ToPagedResultAsync(projected, query.Page, query.PageSize, ct));
    }

    public async Task<ApiResult<List<DepartmentDto>>> GetActiveDepartmentsAsync(CancellationToken ct = default)
    {
        await using var db = await dbFactory.CreateDbContextAsync(ct);
        var items = await SelectDtos(
            db.Departements.AsNoTracking().Where(d => d.IsActive).OrderBy(d => d.Name))
            .ToListAsync(ct);

        return ApiResult<List<DepartmentDto>>.Success(items);
    }

    public async Task<ApiResult<DepartmentDto>> GetDepartmentByIdAsync(Guid id, CancellationToken ct = default)
    {
        await using var db = await dbFactory.CreateDbContextAsync(ct);
        var dept = await SelectDtos(db.Departements.AsNoTracking().Where(d => d.Id == id))
            .FirstOrDefaultAsync(ct);

        return dept is null
            ? ApiResult<DepartmentDto>.Failure(404, "Departemen tidak ditemukan.")
            : ApiResult<DepartmentDto>.Success(dept);
    }

    public async Task<ApiResult<DepartmentDto>> CreateDepartmentAsync(DepartmentUpsertRequest request, CancellationToken ct = default)
    {
        var validation = DepartmentValidator.Validate(request);
        if (!validation.IsValid)
        {
            return ApiResult<DepartmentDto>.Failure(422, "Validasi departemen gagal.", ValidationHelpers.ToErrorDictionary(validation));
        }

        await using var db = await dbFactory.CreateDbContextAsync(ct);
        var code = MasterDataQueryHelper.NormalizeCode(request.Code);
        if (await db.Departements.AnyAsync(d => d.Code == code, ct))
        {
            return ApiResult<DepartmentDto>.Failure(409, $"Kode departemen \"{code}\" sudah digunakan.");
        }

        var now = DateTime.UtcNow;
        var entity = new Departements
        {
            Id = Guid.NewGuid(),
            Code = code,
            Name = request.Name.Trim(),
            Description = MasterDataQueryHelper.TrimOrNull(request.Description),
            IsActive = request.IsActive,
            CreatedAt = now,
            UpdatedAt = now
        };

        db.Departements.Add(entity);
        await db.SaveChangesAsync(ct);

        return ApiResult<DepartmentDto>.Success(MapDepartment(entity), 201);
    }

    public async Task<ApiResult<DepartmentDto>> UpdateDepartmentAsync(Guid id, DepartmentUpsertRequest request, CancellationToken ct = default)
    {
        var validation = DepartmentValidator.Validate(request);
        if (!validation.IsValid)
        {
            return ApiResult<DepartmentDto>.Failure(422, "Validasi departemen gagal.", ValidationHelpers.ToErrorDictionary(validation));
        }

        await using var db = await dbFactory.CreateDbContextAsync(ct);
        var entity = await db.Departements.FirstOrDefaultAsync(d => d.Id == id, ct);
        if (entity is null)
        {
            return ApiResult<DepartmentDto>.Failure(404, "Departemen tidak ditemukan.");
        }

        var code = MasterDataQueryHelper.NormalizeCode(request.Code);
        if (await db.Departements.AnyAsync(d => d.Id != id && d.Code == code, ct))
        {
            return ApiResult<DepartmentDto>.Failure(409, $"Kode departemen \"{code}\" sudah digunakan.");
        }

        entity.Code = code;
        entity.Name = request.Name.Trim();
        entity.Description = MasterDataQueryHelper.TrimOrNull(request.Description);
        entity.IsActive = request.IsActive;
        entity.UpdatedAt = DateTime.UtcNow;

        await db.SaveChangesAsync(ct);
        return ApiResult<DepartmentDto>.Success(MapDepartment(entity));
    }

    public async Task<ApiResult<bool>> DeleteDepartmentAsync(Guid id, CancellationToken ct = default)
    {
        await using var db = await dbFactory.CreateDbContextAsync(ct);
        var entity = await db.Departements.FirstOrDefaultAsync(d => d.Id == id, ct);
        if (entity is null)
        {
            return ApiResult<bool>.Failure(404, "Departemen tidak ditemukan.");
        }

        if (await db.Users.AnyAsync(u => u.DepartmentId == id, ct))
        {
            return ApiResult<bool>.Failure(409, "Departemen masih digunakan oleh pengguna dan tidak dapat dihapus.");
        }

        db.Departements.Remove(entity);
        await db.SaveChangesAsync(ct);
        return ApiResult<bool>.Success(true);
    }

    private static IQueryable<DepartmentDto> SelectDtos(IQueryable<Departements> query)
        => query.Select(d => new DepartmentDto
        {
            Id = d.Id,
            Code = d.Code,
            Name = d.Name,
            Description = d.Description,
            IsActive = d.IsActive,
            CreatedAt = d.CreatedAt,
            UpdatedAt = d.UpdatedAt
        });

    private static DepartmentDto MapDepartment(Departements d) => new()
    {
        Id = d.Id,
        Code = d.Code,
        Name = d.Name,
        Description = d.Description,
        IsActive = d.IsActive,
        CreatedAt = d.CreatedAt,
        UpdatedAt = d.UpdatedAt
    };
}
