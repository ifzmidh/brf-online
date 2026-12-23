using BrfOnline.Auth;
using BrfOnline.Controllers;
using BrfOnline.Data;
using BrfOnline.Dtos;
using BrfOnline.Entities;
using BrfOnline.Services.RatePriorities;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace BrfOnline.Tests;

public class RatePrioritiesServiceTests
{
    private sealed class TestDbContextFactory(DbContextOptions<AppDbContext> options)
        : IDbContextFactory<AppDbContext>
    {
        public AppDbContext CreateDbContext() => new(options);
    }

    private static (AppDbContext Db, RatePrioritiesService Service) CreateContext()
    {
        var options = new DbContextOptionsBuilder<AppDbContext>()
            .UseInMemoryDatabase($"RatePrioritiesTest_{Guid.NewGuid():N}")
            .Options;
        var factory = new TestDbContextFactory(options);
        return (factory.CreateDbContext(), new RatePrioritiesService(factory));
    }

    [Fact]
    public async Task QuestionRatePrioritiesCrud_ValidatesDuplicatesAndRestrictDelete()
    {
        var (db, service) = CreateContext();
        await using var _ = db;

        // Validation error (422)
        var invalid = await service.CreateQuestionRatePriorityAsync(new QuestionRatePriorityUpsertRequest
        {
            Question = "",
            PriorityPercentage = 0
        });
        Assert.False(invalid.IsSuccess);
        Assert.Equal(422, invalid.StatusCode);

        // Create (201)
        var created = await service.CreateQuestionRatePriorityAsync(new QuestionRatePriorityUpsertRequest
        {
            Question = "  Dampak Strategis  ",
            PriorityPercentage = 40,
            IsActive = true
        });
        Assert.True(created.IsSuccess);
        Assert.Equal(201, created.StatusCode);
        Assert.Equal("Dampak Strategis", created.Data!.Question);

        // Duplicate case-insensitive (409)
        var duplicate = await service.CreateQuestionRatePriorityAsync(new QuestionRatePriorityUpsertRequest
        {
            Question = "dampak strategis",
            PriorityPercentage = 30
        });
        Assert.False(duplicate.IsSuccess);
        Assert.Equal(409, duplicate.StatusCode);

        // Update (200) preserves CreatedAt
        var originalCreatedAt = created.Data.CreatedAt;
        var updated = await service.UpdateQuestionRatePriorityAsync(created.Data.Id, new QuestionRatePriorityUpsertRequest
        {
            Question = "Dampak Strategis Korporat",
            PriorityPercentage = 50,
            IsActive = true
        });
        Assert.True(updated.IsSuccess);
        Assert.Equal("Dampak Strategis Korporat", updated.Data!.Question);
        Assert.Equal(50, updated.Data.PriorityPercentage);
        Assert.Equal(originalCreatedAt, updated.Data.CreatedAt);

        // Link to BRF rating -> Restrict Delete (409)
        var brfId = Guid.NewGuid();
        db.Brfs.Add(new Brf { Id = brfId, Title = "BRF Test", RequestType = "New Application", Department = "PROD" });
        await db.SaveChangesAsync();

        var upsertRate = await service.UpsertRatePriorityAsync(new RatePriorityUpsertRequest
        {
            BrfId = brfId,
            QuestionRatePriorityId = created.Data.Id,
            Rate = 85
        });
        Assert.True(upsertRate.IsSuccess);
        Assert.Equal(201, upsertRate.StatusCode);

        var blockedDelete = await service.DeleteQuestionRatePriorityAsync(created.Data.Id);
        Assert.False(blockedDelete.IsSuccess);
        Assert.Equal(409, blockedDelete.StatusCode);

        // Remove rate then delete question (200)
        var rateDeleted = await service.DeleteRatePriorityAsync(upsertRate.Data!.Id);
        Assert.True(rateDeleted.IsSuccess);

        var questionDeleted = await service.DeleteQuestionRatePriorityAsync(created.Data.Id);
        Assert.True(questionDeleted.IsSuccess);
    }

    [Fact]
    public async Task RatePrioritiesUpsert_ValidatesReferencesAndUpdatesExistingPair()
    {
        var (db, service) = CreateContext();
        await using var _ = db;

        // Missing BRF / Question (422)
        var missingRefs = await service.UpsertRatePriorityAsync(new RatePriorityUpsertRequest
        {
            BrfId = Guid.NewGuid(),
            QuestionRatePriorityId = Guid.NewGuid(),
            Rate = 5
        });
        Assert.False(missingRefs.IsSuccess);
        Assert.Equal(422, missingRefs.StatusCode);

        var brfId = Guid.NewGuid();
        db.Brfs.Add(new Brf { Id = brfId, Title = "BRF Prioritas", RequestType = "Enhancement", Department = "HSSE" });
        await db.SaveChangesAsync();

        var q = await service.CreateQuestionRatePriorityAsync(new QuestionRatePriorityUpsertRequest
        {
            Question = "Urgensi Bisnis",
            PriorityPercentage = 60,
            IsActive = true
        });

        // First upsert creates (201)
        var first = await service.UpsertRatePriorityAsync(new RatePriorityUpsertRequest
        {
            BrfId = brfId,
            QuestionRatePriorityId = q.Data!.Id,
            Rate = 70
        });
        Assert.True(first.IsSuccess);
        Assert.Equal(201, first.StatusCode);

        // Second upsert on same (BrfId, QuestionRatePriorityId) updates (200)
        var second = await service.UpsertRatePriorityAsync(new RatePriorityUpsertRequest
        {
            BrfId = brfId,
            QuestionRatePriorityId = q.Data.Id,
            Rate = 90
        });
        Assert.True(second.IsSuccess);
        Assert.Equal(200, second.StatusCode);
        Assert.Equal(first.Data!.Id, second.Data!.Id);
        Assert.Equal(90, second.Data.Rate);

        // GetByBrf returns 1 item with joined Question info
        var byBrf = await service.GetRatePrioritiesByBrfAsync(brfId);
        Assert.True(byBrf.IsSuccess);
        Assert.Single(byBrf.Data!);
        Assert.Equal("Urgensi Bisnis", byBrf.Data![0].Question);
        Assert.Equal(60, byBrf.Data[0].PriorityPercentage);

        // Controller check
        var admin = MockUsers.FindById("admin-1");
        var controller = new RatePrioritiesController(service)
        {
            ControllerContext = new ControllerContext
            {
                HttpContext = new DefaultHttpContext { User = MockUsers.BuildPrincipal(admin) }
            }
        };
        var actionResult = await controller.GetByBrf(brfId, CancellationToken.None);
        var okResult = Assert.IsType<OkObjectResult>(actionResult);
        var items = Assert.IsAssignableFrom<List<RatePriorityDto>>(okResult.Value);
        Assert.Single(items);
    }
}
