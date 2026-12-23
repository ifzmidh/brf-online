using BrfOnline.Auth;
using BrfOnline.Controllers;
using BrfOnline.Data;
using BrfOnline.Dtos;
using BrfOnline.Services.Announcements;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace BrfOnline.Tests;

public class AnnouncementsServiceTests
{
    private sealed class TestDbContextFactory(DbContextOptions<AppDbContext> options)
        : IDbContextFactory<AppDbContext>
    {
        public AppDbContext CreateDbContext() => new(options);
    }

    private static (AppDbContext Db, AnnouncementsService Service) CreateContext()
    {
        var options = new DbContextOptionsBuilder<AppDbContext>()
            .UseInMemoryDatabase($"AnnouncementsTest_{Guid.NewGuid():N}")
            .Options;
        var factory = new TestDbContextFactory(options);
        return (factory.CreateDbContext(), new AnnouncementsService(factory));
    }

    [Fact]
    public void MarkdownRenderer_RendersFormattingAndNeutralizesXss()
    {
        const string markdown = """
            ### Pengumuman

            **Penting:** perhatikan langkah berikut:
            - Poin satu
            - Poin dua

            1. Langkah pertama
            2. Langkah kedua

            [Aman](https://example.com)
            [Bahaya](javascript:alert(1))
            <script>alert('xss')</script>
            <img src="x" onerror="alert(1)" />
            """;

        var html = MarkdownRenderer.ToSafeHtml(markdown);

        Assert.Contains("<h3>Pengumuman</h3>", html);
        Assert.Contains("<strong>Penting:</strong>", html);
        Assert.Contains("<ul>", html);
        Assert.Contains("<ol>", html);
        Assert.Contains("href=\"https://example.com\"", html);
        Assert.DoesNotContain("javascript:", html, StringComparison.OrdinalIgnoreCase);
        Assert.DoesNotContain("<script>", html, StringComparison.OrdinalIgnoreCase);
        Assert.DoesNotContain("<img", html, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public async Task AnnouncementsCrud_EnforcesValidationActiveFilterAndPinOrder()
    {
        var (db, service) = CreateContext();
        await using var _ = db;

        // Validation error (422)
        var invalid = await service.CreateAnnouncementAsync(new AnnouncementUpsertRequest
        {
            Title = "",
            ContentMarkdown = "",
            Category = "InvalidCat"
        }, "Admin");
        Assert.False(invalid.IsSuccess);
        Assert.Equal(422, invalid.StatusCode);

        // Create normal + expired + pinned
        var normal = await service.CreateAnnouncementAsync(new AnnouncementUpsertRequest
        {
            Title = "Info Biasa",
            ContentMarkdown = "- Item **A**",
            Category = "Info",
            IsPinned = false,
            IsPublished = true
        }, "Admin");
        Assert.True(normal.IsSuccess);
        Assert.Equal(201, normal.StatusCode);

        var expired = await service.CreateAnnouncementAsync(new AnnouncementUpsertRequest
        {
            Title = "Sudah Kedaluwarsa",
            ContentMarkdown = "Teks lama",
            Category = "Jadwal",
            IsPublished = true,
            ExpiresAt = DateTime.UtcNow.AddDays(-1)
        }, "Admin");
        Assert.True(expired.IsSuccess);

        var pinned = await service.CreateAnnouncementAsync(new AnnouncementUpsertRequest
        {
            Title = "Penting Disematkan",
            ContentMarkdown = "1. Langkah **wajib**",
            Category = "Penting",
            IsPinned = true,
            IsPublished = true
        }, "Business Solution");
        Assert.True(pinned.IsSuccess);

        // Active announcements exclude expired and order pinned first
        var active = await service.GetActiveAnnouncementsAsync(10);
        Assert.True(active.IsSuccess);
        Assert.Equal(2, active.Data!.Count);
        Assert.Equal("Penting Disematkan", active.Data[0].Title);
        Assert.Equal("Info Biasa", active.Data[1].Title);

        // Toggle pin
        var unpinned = await service.TogglePinAsync(pinned.Data!.Id);
        Assert.True(unpinned.IsSuccess);
        Assert.False(unpinned.Data!.IsPinned);

        // Update + Controller check
        var updated = await service.UpdateAnnouncementAsync(normal.Data!.Id, new AnnouncementUpsertRequest
        {
            Title = "Info Diperbarui",
            ContentMarkdown = "**Update** terbaru",
            Category = "Pemeliharaan",
            IsPinned = true,
            IsPublished = true
        });
        Assert.True(updated.IsSuccess);
        Assert.Equal("Info Diperbarui", updated.Data!.Title);

        var admin = MockUsers.FindById("admin-1");
        var controller = new AnnouncementsController(service)
        {
            ControllerContext = new ControllerContext
            {
                HttpContext = new DefaultHttpContext { User = MockUsers.BuildPrincipal(admin) }
            }
        };
        var activeResult = Assert.IsType<OkObjectResult>(await controller.GetActive(5, CancellationToken.None));
        var activeItems = Assert.IsAssignableFrom<List<AnnouncementDto>>(activeResult.Value);
        Assert.Equal(2, activeItems.Count);
        Assert.Equal("Info Diperbarui", activeItems[0].Title);

        // Delete
        Assert.IsType<NoContentResult>(await controller.Delete(normal.Data.Id, CancellationToken.None));
    }
}
