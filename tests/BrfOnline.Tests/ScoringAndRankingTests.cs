using BrfOnline.Auth;
using BrfOnline.Dtos;
using BrfOnline.Entities;
using BrfOnline.Services.Brf;
using BrfOnline.Services.Scoring;
using Microsoft.JSInterop;

namespace BrfOnline.Tests;

public class ScoringAndRankingTests
{
    private sealed class StubJsRuntime : IJSRuntime
    {
        public ValueTask<TValue> InvokeAsync<TValue>(string identifier, object?[]? args)
            => ValueTask.FromResult(default(TValue)!);

        public ValueTask<TValue> InvokeAsync<TValue>(string identifier, CancellationToken cancellationToken, object?[]? args)
            => ValueTask.FromResult(default(TValue)!);
    }

    [Fact]
    public void ScoreCalculator_CalculatesWeightedTotalCorrectly()
    {
        List<ScoreEntry> entries =
        [
            new() { Weight = 30, MaxValue = 5, Value = 5 }, // 30.00
            new() { Weight = 25, MaxValue = 5, Value = 4 }, // 20.00
            new() { Weight = 20, MaxValue = 5, Value = 4 }, // 16.00
            new() { Weight = 15, MaxValue = 5, Value = 4 }, // 12.00
            new() { Weight = 10, MaxValue = 5, Value = 4 }  // 8.00 -> Total 86.00
        ];

        Assert.Equal(86m, ScoreCalculator.CalculateTotal(entries));
    }

    [Fact]
    public void ScoreCalculator_DetectsCriteriaSnapshotChanges()
    {
        var id = Guid.NewGuid();
        var score = new BrfScore
        {
            Entries = [new() { CriterionId = id, CriterionName = "Business Value", Weight = 30, MaxValue = 5, Value = 4 }]
        };

        List<ScoreCriterion> same =
        [
            new() { Id = id, Name = "Business Value", Weight = 30, IsActive = true, Levels = [new() { Value = 5 }] }
        ];
        Assert.False(ScoreCalculator.HasCriteriaChanged(score, same));

        List<ScoreCriterion> changedWeight =
        [
            new() { Id = id, Name = "Business Value", Weight = 40, IsActive = true, Levels = [new() { Value = 5 }] }
        ];
        Assert.True(ScoreCalculator.HasCriteriaChanged(score, changedWeight));
    }

    [Fact]
    public async Task MockApiClient_SaveCriteria_RejectsWhenWeightNot100()
    {
        var auth = new MockAuthenticationStateProvider(new StubJsRuntime());
        await auth.SwitchUserAsync("admin-1");
        var api = new MockBrfApiClient(new HttpClient(), auth);

        var criteria = (await api.GetCriteriaAsync()).Data!;
        criteria[0].Weight = 10; // Total jadi 80%

        var res = await api.SaveCriteriaAsync(criteria);
        Assert.False(res.IsSuccess);
        Assert.Equal(422, res.StatusCode);
    }

    [Fact]
    public async Task MockApiClient_SaveScore_TransitionsReviewedToScored_AndAppearsInRanking()
    {
        var auth = new MockAuthenticationStateProvider(new StubJsRuntime());
        await auth.SwitchUserAsync("bs-rina");
        var api = new MockBrfApiClient(new HttpClient(), auth);

        var reviewedId = Guid.Parse("11111111-1111-1111-1111-111111111102");
        var criteria = (await api.GetCriteriaAsync()).Data!;
        var score = new BrfScore
        {
            Entries = criteria.Select(c => new ScoreEntry
            {
                CriterionId = c.Id,
                CriterionName = c.Name,
                Weight = c.Weight,
                MaxValue = 5,
                Value = 5
            }).ToList()
        };

        var saveRes = await api.SaveScoreAsync(reviewedId, score);
        Assert.True(saveRes.IsSuccess);
        Assert.Equal(100m, saveRes.Data!.TotalScore);

        var brfRes = await api.GetBrfAsync(reviewedId);
        Assert.Equal(BrfStatus.Scored, brfRes.Data!.Status);

        var ranking = await api.GetRankingAsync(new RankingQuery());
        Assert.True(ranking.IsSuccess);
        Assert.Equal(reviewedId, ranking.Data![0].BrfId);
        Assert.Equal(1, ranking.Data[0].Rank);
    }
}
