using BrfOnline.Data;
using BrfOnline.Dtos;
using BrfOnline.Entities;
using BrfOnline.Validation;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

namespace BrfOnline.Services.MasterData;

/// <summary>
/// Service CRUD Master Data Users &amp; UsersAuth berbasis EF Core.
/// </summary>
public sealed class UsersService(
    IDbContextFactory<AppDbContext> dbFactory,
    IPasswordHasher<UsersAuth> passwordHasher) : IUsersService
{
    private static readonly CreateUserValidator CreateUserValidator = new();
    private static readonly UpdateUserValidator UpdateUserValidator = new();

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

        var projected = SelectDtos(q.OrderBy(x => x.User.FullName));

        return ApiResult<PagedResult<UserDto>>.Success(
            await MasterDataQueryHelper.ToPagedResultAsync(projected, query.Page, query.PageSize, ct));
    }

    public async Task<ApiResult<UserDto>> GetUserByIdAsync(Guid id, CancellationToken ct = default)
    {
        await using var db = await dbFactory.CreateDbContextAsync(ct);
        var dto = await SelectDtos(BuildUserQuery(db).Where(x => x.User.Id == id))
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
        var email = MasterDataQueryHelper.NormalizeEmail(request.Email);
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
            Description = MasterDataQueryHelper.TrimOrNull(request.Description),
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

        return ApiResult<UserDto>.Success(MapUserDto(user, auth.Email, role, dept), 201);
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

        var email = MasterDataQueryHelper.NormalizeEmail(request.Email);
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
        user.Description = MasterDataQueryHelper.TrimOrNull(request.Description);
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

        return ApiResult<UserDto>.Success(MapUserDto(user, auth.Email, role, dept));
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

    private static IQueryable<UserDto> SelectDtos(IQueryable<UserProjectionSource> query)
        => query.Select(x => new UserDto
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

    private static UserDto MapUserDto(Users user, string email, Roles role, Departements dept) => new()
    {
        Id = user.Id,
        FullName = user.FullName,
        Email = email,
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
    };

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
