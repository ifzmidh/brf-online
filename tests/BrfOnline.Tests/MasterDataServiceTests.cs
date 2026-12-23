using BrfOnline.Auth;
using BrfOnline.Controllers;
using BrfOnline.Data;
using BrfOnline.Dtos;
using BrfOnline.Entities;
using BrfOnline.Services.MasterData;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace BrfOnline.Tests;

public class MasterDataServiceTests
{
    private sealed class TestDbContextFactory(DbContextOptions<AppDbContext> options)
        : IDbContextFactory<AppDbContext>
    {
        public AppDbContext CreateDbContext() => new(options);
    }

    private static (
        AppDbContext Db,
        RolesService Roles,
        DepartmentsService Departments,
        UsersService Users,
        PasswordHasher<UsersAuth> Hasher) CreateContext()
    {
        var options = new DbContextOptionsBuilder<AppDbContext>()
            .UseInMemoryDatabase($"MasterDataTest_{Guid.NewGuid():N}")
            .Options;
        var factory = new TestDbContextFactory(options);
        var db = factory.CreateDbContext();
        var hasher = new PasswordHasher<UsersAuth>();
        return (
            db,
            new RolesService(factory),
            new DepartmentsService(factory),
            new UsersService(factory, hasher),
            hasher);
    }

    [Fact]
    public async Task RolesCrud_EnforcesValidationDuplicatesAndRelations()
    {
        var (db, roles, _, _, _) = CreateContext();
        await using var _ = db;

        // Validation error (422)
        var invalid = await roles.CreateRoleAsync(new RoleUpsertRequest { Code = "", Name = "" });
        Assert.False(invalid.IsSuccess);
        Assert.Equal(422, invalid.StatusCode);
        Assert.NotEmpty(invalid.ValidationErrors);

        // Create (201) + Code normalization
        var created = await roles.CreateRoleAsync(new RoleUpsertRequest
        {
            Code = "  bs_lead ",
            Name = "Business Solution Lead",
            Description = "Lead reviewer",
            IsActive = true
        });
        Assert.True(created.IsSuccess);
        Assert.Equal(201, created.StatusCode);
        Assert.Equal("BS_LEAD", created.Data!.Code);

        // Duplicate code (409)
        var duplicate = await roles.CreateRoleAsync(new RoleUpsertRequest
        {
            Code = "BS_LEAD",
            Name = "Duplicate"
        });
        Assert.False(duplicate.IsSuccess);
        Assert.Equal(409, duplicate.StatusCode);

        // Second inactive role for filter & paging
        await roles.CreateRoleAsync(new RoleUpsertRequest
        {
            Code = "AUDITOR",
            Name = "Auditor",
            IsActive = false
        });

        var activeOnly = await roles.GetRolesAsync(new MasterDataQuery { IsActive = true });
        Assert.True(activeOnly.IsSuccess);
        Assert.Single(activeOnly.Data!.Items);
        Assert.Equal("BS_LEAD", activeOnly.Data.Items[0].Code);

        var search = await roles.GetRolesAsync(new MasterDataQuery { Search = "aud" });
        Assert.Single(search.Data!.Items);
        Assert.Equal("AUDITOR", search.Data.Items[0].Code);

        // Update
        var updated = await roles.UpdateRoleAsync(created.Data.Id, new RoleUpsertRequest
        {
            Code = "BS_ADMIN",
            Name = "BS Admin",
            IsActive = true
        });
        Assert.True(updated.IsSuccess);
        Assert.Equal("BS_ADMIN", updated.Data!.Code);
        Assert.Equal("BS Admin", updated.Data.Name);

        // Delete when unused succeeds
        var deleted = await roles.DeleteRoleAsync(search.Data.Items[0].Id);
        Assert.True(deleted.IsSuccess);

        var missing = await roles.GetRoleByIdAsync(search.Data.Items[0].Id);
        Assert.False(missing.IsSuccess);
        Assert.Equal(404, missing.StatusCode);
    }

    [Fact]
    public async Task DepartmentsCrud_EnforcesValidationDuplicatesAndPaging()
    {
        var (db, _, departments, _, _) = CreateContext();
        await using var _ = db;

        var invalid = await departments.CreateDepartmentAsync(new DepartmentUpsertRequest { Code = "", Name = "IT" });
        Assert.False(invalid.IsSuccess);
        Assert.Equal(422, invalid.StatusCode);

        var d1 = await departments.CreateDepartmentAsync(new DepartmentUpsertRequest { Code = "prod", Name = "Produksi" });
        var d2 = await departments.CreateDepartmentAsync(new DepartmentUpsertRequest { Code = "hsse", Name = "HSSE" });
        var d3 = await departments.CreateDepartmentAsync(new DepartmentUpsertRequest { Code = "expl", Name = "Eksplorasi", IsActive = false });
        Assert.True(d1.IsSuccess && d2.IsSuccess && d3.IsSuccess);
        Assert.Equal("PROD", d1.Data!.Code);

        var dup = await departments.CreateDepartmentAsync(new DepartmentUpsertRequest { Code = "PROD", Name = "Other" });
        Assert.False(dup.IsSuccess);
        Assert.Equal(409, dup.StatusCode);

        var page1 = await departments.GetDepartmentsAsync(new MasterDataQuery { Page = 1, PageSize = 2 });
        Assert.Equal(3, page1.Data!.TotalCount);
        Assert.Equal(2, page1.Data.TotalPages);
        Assert.Equal(2, page1.Data.Items.Count);

        var activeList = await departments.GetActiveDepartmentsAsync();
        Assert.Equal(2, activeList.Data!.Count);

        var updated = await departments.UpdateDepartmentAsync(d2.Data!.Id, new DepartmentUpsertRequest
        {
            Code = "HSSE",
            Name = "HSSE & Sustainability",
            IsActive = true
        });
        Assert.True(updated.IsSuccess);
        Assert.Equal("HSSE & Sustainability", updated.Data!.Name);

        var deleted = await departments.DeleteDepartmentAsync(d3.Data!.Id);
        Assert.True(deleted.IsSuccess);
    }

    [Fact]
    public async Task UsersCrud_HashesPassword_FiltersCorrectly_AndBlocksReferencedMasterDelete()
    {
        var (db, roles, departments, users, hasher) = CreateContext();
        await using var _ = db;

        var role = (await roles.CreateRoleAsync(new RoleUpsertRequest { Code = "USER", Name = "Pemohon" })).Data!;
        var adminRole = (await roles.CreateRoleAsync(new RoleUpsertRequest { Code = "ADMIN", Name = "Admin" })).Data!;
        var dept = (await departments.CreateDepartmentAsync(new DepartmentUpsertRequest { Code = "IT", Name = "IT Ops" })).Data!;

        // Invalid Role/Department -> 422
        var invalidFk = await users.CreateUserAsync(new CreateUserRequest
        {
            FullName = "Test User",
            Email = "test@example.com",
            Password = "password123",
            RoleId = Guid.NewGuid(),
            DepartmentId = dept.Id
        });
        Assert.False(invalidFk.IsSuccess);
        Assert.Equal(422, invalidFk.StatusCode);

        // Create user (201)
        var created = await users.CreateUserAsync(new CreateUserRequest
        {
            FullName = "  Andi Wijaya  ",
            Email = "ANDI@Pertamina.com ",
            Password = "Secret123!",
            Description = "User produksi",
            RoleId = role.Id,
            DepartmentId = dept.Id,
            IsActive = true
        });
        Assert.True(created.IsSuccess);
        Assert.Equal(201, created.StatusCode);
        Assert.Equal("andi@pertamina.com", created.Data!.Email);
        Assert.Equal("USER", created.Data.RoleCode);
        Assert.Equal("IT", created.Data.DepartmentCode);

        // Password is hashed in UsersAuth
        var storedAuth = await db.UsersAuth.SingleAsync(a => a.UserId == created.Data.Id);
        Assert.NotEqual("Secret123!", storedAuth.PasswordHash);
        Assert.Equal(PasswordVerificationResult.Success,
            hasher.VerifyHashedPassword(storedAuth, storedAuth.PasswordHash, "Secret123!"));

        // Duplicate email -> 409
        var dupEmail = await users.CreateUserAsync(new CreateUserRequest
        {
            FullName = "Other",
            Email = "andi@pertamina.com",
            Password = "Password123!",
            RoleId = role.Id,
            DepartmentId = dept.Id
        });
        Assert.False(dupEmail.IsSuccess);
        Assert.Equal(409, dupEmail.StatusCode);

        // Deleting referenced Role or Department is blocked (409)
        var deleteRoleRes = await roles.DeleteRoleAsync(role.Id);
        Assert.False(deleteRoleRes.IsSuccess);
        Assert.Equal(409, deleteRoleRes.StatusCode);

        var deleteDeptRes = await departments.DeleteDepartmentAsync(dept.Id);
        Assert.False(deleteDeptRes.IsSuccess);
        Assert.Equal(409, deleteDeptRes.StatusCode);

        // Update user without changing password keeps existing hash
        var oldHash = storedAuth.PasswordHash;
        var updatedNoPass = await users.UpdateUserAsync(created.Data.Id, new UpdateUserRequest
        {
            FullName = "Andi Wijaya Updated",
            Email = "andi@pertamina.com",
            RoleId = adminRole.Id,
            DepartmentId = dept.Id,
            IsActive = true
        });
        Assert.True(updatedNoPass.IsSuccess);
        Assert.Equal("ADMIN", updatedNoPass.Data!.RoleCode);
        Assert.Equal(oldHash, (await db.UsersAuth.AsNoTracking().SingleAsync(a => a.UserId == created.Data.Id)).PasswordHash);

        // Update with NewPassword rotates hash
        var updatedWithPass = await users.UpdateUserAsync(created.Data.Id, new UpdateUserRequest
        {
            FullName = "Andi Wijaya Updated",
            Email = "andi.new@pertamina.com",
            NewPassword = "NewPassword999!",
            RoleId = adminRole.Id,
            DepartmentId = dept.Id,
            IsActive = false
        });
        Assert.True(updatedWithPass.IsSuccess);
        var rotatedAuth = await db.UsersAuth.AsNoTracking().SingleAsync(a => a.UserId == created.Data.Id);
        Assert.Equal(PasswordVerificationResult.Success,
            hasher.VerifyHashedPassword(rotatedAuth, rotatedAuth.PasswordHash, "NewPassword999!"));

        // Filter query
        var filtered = await users.GetUsersAsync(new UserListQuery
        {
            RoleId = adminRole.Id,
            DepartmentId = dept.Id,
            IsActive = false,
            Search = "andi.new"
        });
        Assert.Single(filtered.Data!.Items);

        // Delete removes User and UsersAuth
        var deleted = await users.DeleteUserAsync(created.Data.Id);
        Assert.True(deleted.IsSuccess);
        Assert.False(await db.Users.AnyAsync(u => u.Id == created.Data.Id));
        Assert.False(await db.UsersAuth.AnyAsync(a => a.UserId == created.Data.Id));

        // Now unused role & department can be deleted
        Assert.True((await roles.DeleteRoleAsync(role.Id)).IsSuccess);
        Assert.True((await departments.DeleteDepartmentAsync(dept.Id)).IsSuccess);
    }

    [Fact]
    public async Task MasterDataController_CrudEndpoints_WorkEndToEnd()
    {
        var (db, roles, departments, users, _) = CreateContext();
        await using var _ = db;

        var admin = MockUsers.FindById("admin-1");
        var timelineOptions = new DbContextOptionsBuilder<AppDbContext>()
            .UseInMemoryDatabase($"MasterDataTimeline_{Guid.NewGuid():N}")
            .Options;
        var controller = new MasterDataController(roles, departments, users, new TimelineService(new TestDbContextFactory(timelineOptions)))
        {
            ControllerContext = new ControllerContext
            {
                HttpContext = new DefaultHttpContext { User = MockUsers.BuildPrincipal(admin) }
            }
        };

        var roleCreated = Assert.IsType<ObjectResult>(
            await controller.CreateRole(new RoleUpsertRequest { Code = "BA", Name = "Business Analyst" }, CancellationToken.None));
        Assert.Equal(StatusCodes.Status201Created, roleCreated.StatusCode);
        var roleDto = Assert.IsType<RoleDto>(roleCreated.Value);

        var deptCreated = Assert.IsType<ObjectResult>(
            await controller.CreateDepartment(new DepartmentUpsertRequest { Code = "BSOL", Name = "Business Solution" }, CancellationToken.None));
        Assert.Equal(StatusCodes.Status201Created, deptCreated.StatusCode);
        var deptDto = Assert.IsType<DepartmentDto>(deptCreated.Value);

        var userCreated = Assert.IsType<ObjectResult>(
            await controller.CreateUser(new CreateUserRequest
            {
                FullName = "Rina Kusuma",
                Email = "rina@pertamina-placeholder.com",
                Password = "Password123!",
                RoleId = roleDto.Id,
                DepartmentId = deptDto.Id
            }, CancellationToken.None));
        Assert.Equal(StatusCodes.Status201Created, userCreated.StatusCode);
        var userDto = Assert.IsType<UserDto>(userCreated.Value);

        var usersOk = Assert.IsType<OkObjectResult>(await controller.GetUsers(new UserListQuery(), CancellationToken.None));
        var pagedUsers = Assert.IsType<PagedResult<UserDto>>(usersOk.Value);
        Assert.Single(pagedUsers.Items);

        Assert.IsType<NoContentResult>(await controller.DeleteUser(userDto.Id, CancellationToken.None));
        Assert.IsType<NoContentResult>(await controller.DeleteRole(roleDto.Id, CancellationToken.None));
        Assert.IsType<NoContentResult>(await controller.DeleteDepartment(deptDto.Id, CancellationToken.None));
    }

    [Fact]
    public async Task MasterDataServices_SupportConcurrentQueriesWithoutDbContextConflict()
    {
        var (db, roles, departments, users, _) = CreateContext();
        await using var _ = db;

        var rolesTask = roles.GetActiveRolesAsync();
        var deptsTask = departments.GetActiveDepartmentsAsync();
        var usersTask = users.GetUsersAsync(new UserListQuery());

        await Task.WhenAll(rolesTask, deptsTask, usersTask);

        Assert.True((await rolesTask).IsSuccess);
        Assert.True((await deptsTask).IsSuccess);
        Assert.True((await usersTask).IsSuccess);
    }
}
