using System.Text.Encodings.Web;
using BrfOnline.Auth;
using BrfOnline.Controllers;
using BrfOnline.Dtos;
using BrfOnline.Entities;
using BrfOnline.Services.Brf;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;

namespace BrfOnline.Tests;

public class MvcControllerTests
{
    private static TController WithUser<TController>(TController controller, string userId)
        where TController : ControllerBase
    {
        var user = MockUsers.FindById(userId);
        controller.ControllerContext = new ControllerContext
        {
            HttpContext = new DefaultHttpContext
            {
                User = MockUsers.BuildPrincipal(user)
            }
        };
        return controller;
    }

    [Fact]
    public void BrfController_GetAll_FiltersByAuthenticatedUser_AndCreateReturns201()
    {
        var store = new BrfStore();
        var controller = WithUser(new BrfController(store), "pemohon-prod");

        var listResult = Assert.IsType<OkObjectResult>(controller.GetAll(new BrfListQuery { PageSize = 50 }));
        var paged = Assert.IsType<PagedResult<Brf>>(listResult.Value);
        Assert.All(paged.Items, b => Assert.Equal("Andi Wijaya", b.FilledBy));

        var createResult = Assert.IsType<ObjectResult>(controller.Create(new Brf { Title = "Usulan via MVC Controller" }));
        Assert.Equal(StatusCodes.Status201Created, createResult.StatusCode);
        var created = Assert.IsType<Brf>(createResult.Value);
        Assert.Equal(BrfStatus.Draft, created.Status);

        var deleteResult = controller.Delete(created.Id);
        Assert.IsType<NoContentResult>(deleteResult);
    }

    [Fact]
    public async Task BrfController_ExportPdf_ReturnsFileContentResult()
    {
        var store = new BrfStore();
        var controller = WithUser(new BrfController(store), "bs-rina");

        var scoredId = Guid.Parse("11111111-1111-1111-1111-111111111101");
        var actionResult = await controller.ExportPdf(scoredId, CancellationToken.None);

        var fileResult = Assert.IsType<FileContentResult>(actionResult);
        Assert.Equal("application/pdf", fileResult.ContentType);
        Assert.EndsWith(".pdf", fileResult.FileDownloadName);
        Assert.NotEmpty(fileResult.FileContents);
    }

    [Fact]
    public void ScoringCriteriaAndRankingControllers_WorkEndToEnd()
    {
        var store = new BrfStore();
        var criteriaCtrl = WithUser(new CriteriaController(store), "admin-1");
        var criteriaRes = Assert.IsType<OkObjectResult>(criteriaCtrl.GetCriteria());
        var criteria = Assert.IsType<List<ScoreCriterion>>(criteriaRes.Value);
        Assert.NotEmpty(criteria);

        var scoringCtrl = WithUser(new ScoringController(store), "bs-rina");
        var reviewedId = Guid.Parse("11111111-1111-1111-1111-111111111102");
        var saveRes = Assert.IsType<OkObjectResult>(scoringCtrl.SaveScore(reviewedId, new BrfScore
        {
            Entries = criteria.Select(c => new ScoreEntry
            {
                CriterionId = c.Id,
                CriterionName = c.Name,
                Weight = c.Weight,
                MaxValue = 5,
                Value = 5
            }).ToList()
        }));
        var savedScore = Assert.IsType<BrfScore>(saveRes.Value);
        Assert.Equal(100m, savedScore.TotalScore);

        var rankingCtrl = WithUser(new RankingController(store), "bs-rina");
        var rankRes = Assert.IsType<OkObjectResult>(rankingCtrl.GetRanking(new RankingQuery()));
        var ranking = Assert.IsType<List<RankingItem>>(rankRes.Value);
        Assert.Equal(reviewedId, ranking[0].BrfId);
    }

    [Fact]
    public async Task Store_EnforcesOwnershipOnScoreAndPdf_AndClonesCriteria()
    {
        var store = new BrfStore();
        var pemohonProd = MockUsers.FindById("pemohon-prod"); // Andi Wijaya
        var otherBrfId = Guid.Parse("11111111-1111-1111-1111-111111111102"); // milik Siti Rahmawati

        var scoreRes = store.GetScore(otherBrfId, pemohonProd);
        Assert.False(scoreRes.IsSuccess);
        Assert.Equal(403, scoreRes.StatusCode);

        var pdfRes = await store.GetPdfAsync(otherBrfId, pemohonProd);
        Assert.False(pdfRes.IsSuccess);
        Assert.Equal(403, pdfRes.StatusCode);

        var criteria1 = store.GetCriteria().Data!;
        criteria1[0].Weight = 999m;
        var criteria2 = store.GetCriteria().Data!;
        Assert.NotEqual(999m, criteria2[0].Weight);
    }

    [Fact]
    public void Store_SaveScore_IgnoresClientWeight_AndValidatesConclusion()
    {
        var store = new BrfStore();
        var bs = MockUsers.FindById("bs-rina");
        var finalId = Guid.Parse("11111111-1111-1111-1111-111111111103");

        var invalidConclusion = store.SaveConclusion(finalId, new Conclusion(), bs);
        Assert.False(invalidConclusion.IsSuccess);
        Assert.Equal(422, invalidConclusion.StatusCode);

        var reviewedId = Guid.Parse("11111111-1111-1111-1111-111111111102");
        var criteria = store.GetCriteria().Data!;
        var tamperedScore = new BrfScore
        {
            Entries = criteria.Select(c => new ScoreEntry
            {
                CriterionId = c.Id,
                CriterionName = "Tampered",
                Weight = 999m,
                MaxValue = 1,
                Value = 5
            }).ToList()
        };

        var saved = store.SaveScore(reviewedId, tamperedScore, bs);
        Assert.True(saved.IsSuccess);
        Assert.Equal(100m, saved.Data!.TotalScore);
        Assert.All(saved.Data.Entries, e => Assert.NotEqual("Tampered", e.CriterionName));
    }

    [Fact]
    public void BrfController_GetSummary_ReturnsAccurateCounts()
    {
        var store = new BrfStore();
        var controller = WithUser(new BrfController(store), "bs-rina");

        var ok = Assert.IsType<OkObjectResult>(controller.GetSummary());
        var summary = Assert.IsType<BrfDashboardSummary>(ok.Value);
        Assert.True(summary.TotalCount >= 5);
        Assert.True(summary.TopBrfs.Count <= 5);
    }

    private sealed class StubOptionsMonitor : IOptionsMonitor<AuthenticationSchemeOptions>
    {
        public AuthenticationSchemeOptions CurrentValue => new();
        public AuthenticationSchemeOptions Get(string? name) => CurrentValue;
        public IDisposable? OnChange(Action<AuthenticationSchemeOptions, string?> listener) => null;
    }

    [Fact]
    public async Task MockAuthHandler_ReturnsNoResultWhenUnauthenticated_AndSucceedsWithValidHeader()
    {
        var scheme = new AuthenticationScheme(MockAuthHandler.SchemeName, null, typeof(MockAuthHandler));

        var anonContext = new DefaultHttpContext();
        var anonHandler = new MockAuthHandler(new StubOptionsMonitor(), NullLoggerFactory.Instance, UrlEncoder.Default);
        await anonHandler.InitializeAsync(scheme, anonContext);
        var anonResult = await anonHandler.AuthenticateAsync();
        Assert.True(anonResult.None);

        var authContext = new DefaultHttpContext();
        authContext.Request.Headers[MockAuthHandler.HeaderName] = "admin-1";
        var authHandler = new MockAuthHandler(new StubOptionsMonitor(), NullLoggerFactory.Instance, UrlEncoder.Default);
        await authHandler.InitializeAsync(scheme, authContext);
        var authResult = await authHandler.AuthenticateAsync();
        Assert.True(authResult.Succeeded);
        Assert.Equal("admin-1", authResult.Principal?.FindFirst(System.Security.Claims.ClaimTypes.NameIdentifier)?.Value);
    }
}
