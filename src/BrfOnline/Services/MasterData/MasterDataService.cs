using BrfOnline.Data;
using BrfOnline.Dtos;
using BrfOnline.Entities;
using BrfOnline.Validation;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

namespace BrfOnline.Services.MasterData;

/// <summary>
/// Service CRUD Master Data (Roles, Departements, Users) berbasis EF Core.
/// Menggunakan IDbContextFactory agar aman untuk operasi paralel di Blazor Interactive Server.
/// </summary>
public sealed class MasterDataService(
    IDbContextFactory<AppDbContext> dbFactory,
    IPasswordHasher<UsersAuth> passwordHasher) : IMasterDataService
{
    private static readonly RoleUpsertValidator RoleValidator = new();
    private static readonly DepartmentUpsertValidator DepartmentValidator = new();
    private static readonly CreateUserValidator CreateUserValidator = new();
    private static readonly UpdateUserValidator UpdateUserValidator = new();

    #region Roles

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

        var projected = q
            .OrderBy(r => r.Code)
            .Select(r => new RoleDto
            {
                Id = r.Id,
                Code = r.Code,
                Name = r.Name,
                Description = r.Description,
                IsActive = r.IsActive,
                CreatedAt = r.CreatedAt,
                UpdatedAt = r.UpdatedAt
            });

        return ApiResult<PagedResult<RoleDto>>.Success(
            await ToPagedResultAsync(projected, query.Page, query.PageSize, ct));
    }

    public async Task<ApiResult<List<RoleDto>>> GetActiveRolesAsync(CancellationToken ct = default)
    {
        await using var db = await dbFactory.CreateDbContextAsync(ct);
        var items = await db.Roles
            .AsNoTracking()
            .Where(r => r.IsActive)
            .OrderBy(r => r.Name)
            .Select(r => new RoleDto
            {
                Id = r.Id,
                Code = r.Code,
                Name = r.Name,
                Description = r.Description,
                IsActive = r.IsActive,
                CreatedAt = r.CreatedAt,
                UpdatedAt = r.UpdatedAt
            })
            .ToListAsync(ct);

        return ApiResult<List<RoleDto>>.Success(items);
    }

    public async Task<ApiResult<RoleDto>> GetRoleByIdAsync(Guid id, CancellationToken ct = default)
    {
        await using var db = await dbFactory.CreateDbContextAsync(ct);
        var role = await db.Roles
            .AsNoTracking()
            .Where(r => r.Id == id)
            .Select(r => new RoleDto
            {
                Id = r.Id,
                Code = r.Code,
                Name = r.Name,
                Description = r.Description,
                IsActive = r.IsActive,
                CreatedAt = r.CreatedAt,
                UpdatedAt = r.UpdatedAt
            })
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
        var code = NormalizeCode(request.Code);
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
            Description = TrimOrNull(request.Description),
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

        var code = NormalizeCode(request.Code);
        if (await db.Roles.AnyAsync(r => r.Id != id && r.Code == code, ct))
        {
            return ApiResult<RoleDto>.Failure(409, $"Kode role \"{code}\" sudah digunakan.");
        }

        entity.Code = code;
        entity.Name = request.Name.Trim();
        entity.Description = TrimOrNull(request.Description);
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

    #endregion

    #region Departments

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

        var projected = q
            .OrderBy(d => d.Code)
            .Select(d => new DepartmentDto
            {
                Id = d.Id,
                Code = d.Code,
                Name = d.Name,
                Description = d.Description,
                IsActive = d.IsActive,
                CreatedAt = d.CreatedAt,
                UpdatedAt = d.UpdatedAt
            });

        return ApiResult<PagedResult<DepartmentDto>>.Success(
            await ToPagedResultAsync(projected, query.Page, query.PageSize, ct));
    }

    public async Task<ApiResult<List<DepartmentDto>>> GetActiveDepartmentsAsync(CancellationToken ct = default)
    {
        await using var db = await dbFactory.CreateDbContextAsync(ct);
        var items = await db.Departements
            .AsNoTracking()
            .Where(d => d.IsActive)
            .OrderBy(d => d.Name)
            .Select(d => new DepartmentDto
            {
                Id = d.Id,
                Code = d.Code,
                Name = d.Name,
                Description = d.Description,
                IsActive = d.IsActive,
                CreatedAt = d.CreatedAt,
                UpdatedAt = d.UpdatedAt
            })
            .ToListAsync(ct);

        return ApiResult<List<DepartmentDto>>.Success(items);
    }

    public async Task<ApiResult<DepartmentDto>> GetDepartmentByIdAsync(Guid id, CancellationToken ct = default)
    {
        await using var db = await dbFactory.CreateDbContextAsync(ct);
        var dept = await db.Departements
            .AsNoTracking()
            .Where(d => d.Id == id)
            .Select(d => new DepartmentDto
            {
                Id = d.Id,
                Code = d.Code,
                Name = d.Name,
                Description = d.Description,
                IsActive = d.IsActive,
                CreatedAt = d.CreatedAt,
                UpdatedAt = d.UpdatedAt
            })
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
        var code = NormalizeCode(request.Code);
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
            Description = TrimOrNull(request.Description),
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

        var code = NormalizeCode(request.Code);
        if (await db.Departements.AnyAsync(d => d.Id != id && d.Code == code, ct))
        {
            return ApiResult<DepartmentDto>.Failure(409, $"Kode departemen \"{code}\" sudah digunakan.");
        }

        entity.Code = code;
        entity.Name = request.Name.Trim();
        entity.Description = TrimOrNull(request.Description);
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

    #endregion

    #region Users

    public async Task<ApiResult<PagedResult<UserDto>>> GetUsersAsync(UserListQuery query, CancellationToken ct = default)
    {
        await using var db = await dbFactory.CreateDbContextAsync(ct);
        var q = BuildUserQuery(db);

        if (!string.IsNullOrWhiteSpace(query.Search))
        {
            var term = query.Search.Trim().ToLowerInvariant();
            q = q.Where(x =>
                x.User.FullName.ToLower().Contains(term) ||
                x.Email.ToLower().Contains(term));
        }

        if (query.RoleId.HasValue)
        {
            var roleId = query.RoleId.Value;
            q = q.Where(x => x.User.RoleId == roleId);
        }

        if (query.DepartmentId.HasValue)
        {
            var deptId = query.DepartmentId.Value;
            q = q.Where(x => x.User.DepartmentId == deptId);
        }

        if (query.IsActive.HasValue)
        {
            var active = query.IsActive.Value;
            q = q.Where(x => x.User.IsActive == active);
        }

        var projected = q
            .OrderBy(x => x.User.FullName)
            .Select(x => new UserDto
            {
                Id = x.User.Id,
                FullName = x.User.FullName,
                Email = x.Email,
                Description = x.User.Description,
                IsActive = x.User.IsActive,
                RoleId = x.User.RoleId,
                RoleCode = x.RoleCode,
                RoleName = x.RoleName,
                DepartmentId = x.User.DepartmentId,
                DepartmentCode = x.DepartmentCode,
                DepartmentName = x.DepartmentName,
                CreatedAt = x.User.CreatedAt,
                UpdatedAt = x.User.UpdatedAt
            });

        return ApiResult<PagedResult<UserDto>>.Success(
            await ToPagedResultAsync(projected, query.Page, query.PageSize, ct));
    }

    public async Task<ApiResult<UserDto>> GetUserByIdAsync(Guid id, CancellationToken ct = default)
    {
        await using var db = await dbFactory.CreateDbContextAsync(ct);
        var dto = await BuildUserQuery(db)
            .Where(x => x.User.Id == id)
            .Select(x => new UserDto
            {
                Id = x.User.Id,
                FullName = x.User.FullName,
                Email = x.Email,
                Description = x.User.Description,
                IsActive = x.User.IsActive,
                RoleId = x.User.RoleId,
                RoleCode = x.RoleCode,
                RoleName = x.RoleName,
                DepartmentId = x.User.DepartmentId,
                DepartmentCode = x.DepartmentCode,
                DepartmentName = x.DepartmentName,
                CreatedAt = x.User.CreatedAt,
                UpdatedAt = x.User.UpdatedAt
            })
            .FirstOrDefaultAsync(ct);

        return dto is null
            ? ApiResult<UserDto>.Failure(404, "Pengguna tidak ditemukan.")
            : ApiResult<UserDto>.Success(dto);
    }

    public async Task<ApiResult<UserDto>> CreateUserAsync(CreateUserRequest request, CancellationToken ct = default)
    {
        var validation = CreateUserValidator.Validate(request);
        if (!validation.IsValid)
        {
            return ApiResult<UserDto>.Failure(422, "Validasi pengguna gagal.", ValidationHelpers.ToErrorDictionary(validation));
        }

        await using var db = await dbFactory.CreateDbContextAsync(ct);
        var email = NormalizeEmail(request.Email);
        if (await db.UsersAuth.AnyAsync(a => a.Email == email, ct))
        {
            return ApiResult<UserDto>.Failure(409, $"Email \"{email}\" sudah terdaftar.");
        }

        var role = await db.Roles.AsNoTracking().FirstOrDefaultAsync(r => r.Id == request.RoleId, ct);
        if (role is null)
        {
            return ApiResult<UserDto>.Failure(422, "Role yang dipilih tidak ditemukan.");
        }

        var dept = await db.Departements.AsNoTracking().FirstOrDefaultAsync(d => d.Id == request.DepartmentId, ct);
        if (dept is null)
        {
            return ApiResult<UserDto>.Failure(422, "Departemen yang dipilih tidak ditemukan.");
        }

        var now = DateTime.UtcNow;
        var user = new Users
        {
            Id = Guid.NewGuid(),
            FullName = request.FullName.Trim(),
            Description = TrimOrNull(request.Description),
            IsActive = request.IsActive,
            RoleId = role.Id,
            DepartmentId = dept.Id,
            CreatedAt = now,
            UpdatedAt = now
        };

        var auth = new UsersAuth
        {
            Id = Guid.NewGuid(),
            UserId = user.Id,
            Email = email,
            PasswordHash = string.Empty,
            Otp = string.Empty,
            CreatedAt = now,
            UpdatedAt = now
        };
        auth.PasswordHash = passwordHasher.HashPassword(auth, request.Password);

        db.Users.Add(user);
        db.UsersAuth.Add(auth);
        await db.SaveChangesAsync(ct);

        return ApiResult<UserDto>.Success(new UserDto
        {
            Id = user.Id,
            FullName = user.FullName,
            Email = auth.Email,
            Description = user.Description,
            IsActive = user.IsActive,
            RoleId = role.Id,
            RoleCode = role.Code,
            RoleName = role.Name,
            DepartmentId = dept.Id,
            DepartmentCode = dept.Code,
            DepartmentName = dept.Name,
            CreatedAt = user.CreatedAt,
            UpdatedAt = user.UpdatedAt
        }, 201);
    }

    public async Task<ApiResult<UserDto>> UpdateUserAsync(Guid id, UpdateUserRequest request, CancellationToken ct = default)
    {
        var validation = UpdateUserValidator.Validate(request);
        if (!validation.IsValid)
        {
            return ApiResult<UserDto>.Failure(422, "Validasi pengguna gagal.", ValidationHelpers.ToErrorDictionary(validation));
        }

        await using var db = await dbFactory.CreateDbContextAsync(ct);
        var user = await db.Users.FirstOrDefaultAsync(u => u.Id == id, ct);
        if (user is null)
        {
            return ApiResult<UserDto>.Failure(404, "Pengguna tidak ditemukan.");
        }

        var auth = await db.UsersAuth.FirstOrDefaultAsync(a => a.UserId == id, ct);
        if (auth is null)
        {
            return ApiResult<UserDto>.Failure(404, "Data kredensial pengguna tidak ditemukan.");
        }

        var email = NormalizeEmail(request.Email);
        if (await db.UsersAuth.AnyAsync(a => a.UserId != id && a.Email == email, ct))
        {
            return ApiResult<UserDto>.Failure(409, $"Email \"{email}\" sudah terdaftar.");
        }

        var role = await db.Roles.AsNoTracking().FirstOrDefaultAsync(r => r.Id == request.RoleId, ct);
        if (role is null)
        {
            return ApiResult<UserDto>.Failure(422, "Role yang dipilih tidak ditemukan.");
        }

        var dept = await db.Departements.AsNoTracking().FirstOrDefaultAsync(d => d.Id == request.DepartmentId, ct);
        if (dept is null)
        {
            return ApiResult<UserDto>.Failure(422, "Departemen yang dipilih tidak ditemukan.");
        }

        var now = DateTime.UtcNow;
        user.FullName = request.FullName.Trim();
        user.Description = TrimOrNull(request.Description);
        user.IsActive = request.IsActive;
        user.RoleId = role.Id;
        user.DepartmentId = dept.Id;
        user.UpdatedAt = now;

        auth.Email = email;
        if (!string.IsNullOrEmpty(request.NewPassword))
        {
            auth.PasswordHash = passwordHasher.HashPassword(auth, request.NewPassword);
        }
        auth.UpdatedAt = now;

        await db.SaveChangesAsync(ct);

        return ApiResult<UserDto>.Success(new UserDto
        {
            Id = user.Id,
            FullName = user.FullName,
            Email = auth.Email,
            Description = user.Description,
            IsActive = user.IsActive,
            RoleId = role.Id,
            RoleCode = role.Code,
            RoleName = role.Name,
            DepartmentId = dept.Id,
            DepartmentCode = dept.Code,
            DepartmentName = dept.Name,
            CreatedAt = user.CreatedAt,
            UpdatedAt = user.UpdatedAt
        });
    }

    public async Task<ApiResult<bool>> DeleteUserAsync(Guid id, CancellationToken ct = default)
    {
        await using var db = await dbFactory.CreateDbContextAsync(ct);
        var user = await db.Users.FirstOrDefaultAsync(u => u.Id == id, ct);
        if (user is null)
        {
            return ApiResult<bool>.Failure(404, "Pengguna tidak ditemukan.");
        }

        var auth = await db.UsersAuth.FirstOrDefaultAsync(a => a.UserId == id, ct);
        if (auth is not null)
        {
            db.UsersAuth.Remove(auth);
        }

        db.Users.Remove(user);
        await db.SaveChangesAsync(ct);
        return ApiResult<bool>.Success(true);
    }

    #endregion

    private static IQueryable<UserProjectionSource> BuildUserQuery(AppDbContext db)
    {
        return from u in db.Users.AsNoTracking()
               join a in db.UsersAuth.AsNoTracking() on u.Id equals a.UserId
               join r in db.Roles.AsNoTracking() on u.RoleId equals r.Id
               join d in db.Departements.AsNoTracking() on u.DepartmentId equals d.Id
               select new UserProjectionSource
               {
                   User = u,
                   Email = a.Email,
                   RoleCode = r.Code,
                   RoleName = r.Name,
                   DepartmentCode = d.Code,
                   DepartmentName = d.Name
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

    private static string NormalizeCode(string code) => code.Trim().ToUpperInvariant();
    private static string NormalizeEmail(string email) => email.Trim().ToLowerInvariant();
    private static string? TrimOrNull(string? value)
        => string.IsNullOrWhiteSpace(value) ? null : value.Trim();

    private sealed class UserProjectionSource
    {
        public Users User { get; init; } = default!;
        public string Email { get; init; } = string.Empty;
        public string RoleCode { get; init; } = string.Empty;
        public string RoleName { get; init; } = string.Empty;
        public string DepartmentCode { get; init; } = string.Empty;
        public string DepartmentName { get; init; } = string.Empty;
    }
}
