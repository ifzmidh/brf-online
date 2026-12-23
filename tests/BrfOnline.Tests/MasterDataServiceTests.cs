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

    private static (AppDbContext Db, MasterDataService Service, PasswordHasher<UsersAuth> Hasher) CreateContext()
    {
        var options = new DbContextOptionsBuilder<AppDbContext>()
            .UseInMemoryDatabase($"MasterDataTest_{Guid.NewGuid():N}")
            .Options;
        var factory = new TestDbContextFactory(options);
        var db = factory.CreateDbContext();
        var hasher = new PasswordHasher<UsersAuth>();
        var service = new MasterDataService(factory, hasher);
        return (db, service, hasher);
    }

    [Fact]
    public async Task RolesCrud_EnforcesValidationDuplicatesAndRelations()
    {
        var (db, service, _) = CreateContext();
        await using var _ = db;

        // Validation error (422)
        var invalid = await service.CreateRoleAsync(new RoleUpsertRequest { Code = "", Name = "" });
        Assert.False(invalid.IsSuccess);
        Assert.Equal(422, invalid.StatusCode);
        Assert.NotEmpty(invalid.ValidationErrors);

        // Create (201) + Code normalization
        var created = await service.CreateRoleAsync(new RoleUpsertRequest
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
        var duplicate = await service.CreateRoleAsync(new RoleUpsertRequest
        {
            Code = "BS_LEAD",
            Name = "Duplicate"
        });
        Assert.False(duplicate.IsSuccess);
        Assert.Equal(409, duplicate.StatusCode);

        // Second inactive role for filter & paging
        await service.CreateRoleAsync(new RoleUpsertRequest
        {
            Code = "AUDITOR",
            Name = "Auditor",
            IsActive = false
        });

        var activeOnly = await service.GetRolesAsync(new MasterDataQuery { IsActive = true });
        Assert.True(activeOnly.IsSuccess);
        Assert.Single(activeOnly.Data!.Items);
        Assert.Equal("BS_LEAD", activeOnly.Data.Items[0].Code);

        var search = await service.GetRolesAsync(new MasterDataQuery { Search = "aud" });
        Assert.Single(search.Data!.Items);
        Assert.Equal("AUDITOR", search.Data.Items[0].Code);

        // Update
        var updated = await service.UpdateRoleAsync(created.Data.Id, new RoleUpsertRequest
        {
            Code = "BS_ADMIN",
            Name = "BS Admin",
            IsActive = true
        });
        Assert.True(updated.IsSuccess);
        Assert.Equal("BS_ADMIN", updated.Data!.Code);
        Assert.Equal("BS Admin", updated.Data.Name);

        // Delete when unused succeeds
        var deleted = await service.DeleteRoleAsync(search.Data.Items[0].Id);
        Assert.True(deleted.IsSuccess);

        var missing = await service.GetRoleByIdAsync(search.Data.Items[0].Id);
        Assert.False(missing.IsSuccess);
        Assert.Equal(404, missing.StatusCode);
    }

    [Fact]
    public async Task DepartmentsCrud_EnforcesValidationDuplicatesAndPaging()
    {
        var (db, service, _) = CreateContext();
        await using var _ = db;

        var invalid = await service.CreateDepartmentAsync(new DepartmentUpsertRequest { Code = "", Name = "IT" });
        Assert.False(invalid.IsSuccess);
        Assert.Equal(422, invalid.StatusCode);

        var d1 = await service.CreateDepartmentAsync(new DepartmentUpsertRequest { Code = "prod", Name = "Produksi" });
        var d2 = await service.CreateDepartmentAsync(new DepartmentUpsertRequest { Code = "hsse", Name = "HSSE" });
        var d3 = await service.CreateDepartmentAsync(new DepartmentUpsertRequest { Code = "expl", Name = "Eksplorasi", IsActive = false });
        Assert.True(d1.IsSuccess && d2.IsSuccess && d3.IsSuccess);
        Assert.Equal("PROD", d1.Data!.Code);

        var dup = await service.CreateDepartmentAsync(new DepartmentUpsertRequest { Code = "PROD", Name = "Other" });
        Assert.False(dup.IsSuccess);
        Assert.Equal(409, dup.StatusCode);

        var page1 = await service.GetDepartmentsAsync(new MasterDataQuery { Page = 1, PageSize = 2 });
        Assert.Equal(3, page1.Data!.TotalCount);
        Assert.Equal(2, page1.Data.TotalPages);
        Assert.Equal(2, page1.Data.Items.Count);

        var activeList = await service.GetActiveDepartmentsAsync();
        Assert.Equal(2, activeList.Data!.Count);

        var updated = await service.UpdateDepartmentAsync(d2.Data!.Id, new DepartmentUpsertRequest
        {
            Code = "HSSE",
            Name = "HSSE & Sustainability",
            IsActive = true
        });
        Assert.True(updated.IsSuccess);
        Assert.Equal("HSSE & Sustainability", updated.Data!.Name);

        var deleted = await service.DeleteDepartmentAsync(d3.Data!.Id);
        Assert.True(deleted.IsSuccess);
    }

    [Fact]
    public async Task UsersCrud_HashesPassword_FiltersCorrectly_AndBlocksReferencedMasterDelete()
    {
        var (db, service, hasher) = CreateContext();
        await using var _ = db;

        var role = (await service.CreateRoleAsync(new RoleUpsertRequest { Code = "USER", Name = "Pemohon" })).Data!;
        var adminRole = (await service.CreateRoleAsync(new RoleUpsertRequest { Code = "ADMIN", Name = "Admin" })).Data!;
        var dept = (await service.CreateDepartmentAsync(new DepartmentUpsertRequest { Code = "IT", Name = "IT Ops" })).Data!;

        // Invalid Role/Department -> 422
        var invalidFk = await service.CreateUserAsync(new CreateUserRequest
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
        var created = await service.CreateUserAsync(new CreateUserRequest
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
        var dupEmail = await service.CreateUserAsync(new CreateUserRequest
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
        var deleteRoleRes = await service.DeleteRoleAsync(role.Id);
        Assert.False(deleteRoleRes.IsSuccess);
        Assert.Equal(409, deleteRoleRes.StatusCode);

        var deleteDeptRes = await service.DeleteDepartmentAsync(dept.Id);
        Assert.False(deleteDeptRes.IsSuccess);
        Assert.Equal(409, deleteDeptRes.StatusCode);

        // Update user without changing password keeps existing hash
        var oldHash = storedAuth.PasswordHash;
        var updatedNoPass = await service.UpdateUserAsync(created.Data.Id, new UpdateUserRequest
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
        var updatedWithPass = await service.UpdateUserAsync(created.Data.Id, new UpdateUserRequest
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
        var filtered = await service.GetUsersAsync(new UserListQuery
        {
            RoleId = adminRole.Id,
            DepartmentId = dept.Id,
            IsActive = false,
            Search = "andi.new"
        });
        Assert.Single(filtered.Data!.Items);

        // Delete removes User and UsersAuth
        var deleted = await service.DeleteUserAsync(created.Data.Id);
        Assert.True(deleted.IsSuccess);
        Assert.False(await db.Users.AnyAsync(u => u.Id == created.Data.Id));
        Assert.False(await db.UsersAuth.AnyAsync(a => a.UserId == created.Data.Id));

        // Now unused role & department can be deleted
        Assert.True((await service.DeleteRoleAsync(role.Id)).IsSuccess);
        Assert.True((await service.DeleteDepartmentAsync(dept.Id)).IsSuccess);
    }

    [Fact]
    public async Task MasterDataController_CrudEndpoints_WorkEndToEnd()
    {
        var (db, service, _) = CreateContext();
        await using var _ = db;

        var admin = MockUsers.FindById("admin-1");
        var controller = new MasterDataController(service)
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
    public async Task MasterDataService_SupportsConcurrentQueriesWithoutDbContextConflict()
    {
        var (db, service, _) = CreateContext();
        await using var _ = db;

        var rolesTask = service.GetActiveRolesAsync();
        var deptsTask = service.GetActiveDepartmentsAsync();
        var usersTask = service.GetUsersAsync(new UserListQuery());

        await Task.WhenAll(rolesTask, deptsTask, usersTask);

        Assert.True((await rolesTask).IsSuccess);
        Assert.True((await deptsTask).IsSuccess);
        Assert.True((await usersTask).IsSuccess);
    }
}
