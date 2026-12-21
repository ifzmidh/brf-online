using BrfOnline.Auth;
using BrfOnline.Models;
using BrfOnline.Services.Scoring;

namespace BrfOnline.Services.Api;

public sealed partial class MockBrfApiClient
{
    public Task<ApiResult<BrfScore?>> GetScoreAsync(Guid brfId, CancellationToken ct = default)
    {
        ct.ThrowIfCancellationRequested();
        _scores.TryGetValue(brfId, out var score);
        return Task.FromResult(ApiResult<BrfScore?>.Success(score));
    }

    public Task<ApiResult<BrfScore>> SaveScoreAsync(Guid brfId, BrfScore score, CancellationToken ct = default)
    {
        ct.ThrowIfCancellationRequested();

        if (!HasPermission(Permissions.ScoreWrite))
        {
            return Task.FromResult(ApiResult<BrfScore>.Failure(403, "Anda tidak memiliki izin memberikan skor."));
        }

        var existing = _brfs.FirstOrDefault(b => b.Id == brfId);
        if (existing is null)
        {
            return Task.FromResult(ApiResult<BrfScore>.Failure(404, "Dokumen BRF tidak ditemukan."));
        }

        if (existing.Status is not (BrfStatus.Reviewed or BrfStatus.Scored))
        {
            return Task.FromResult(ApiResult<BrfScore>.Failure(409, "Penilaian hanya dapat dilakukan pada status Reviewed atau Scored."));
        }

        var total = ScoreCalculator.CalculateTotal(score.Entries);

        score.BrfId = brfId;
        score.TotalScore = total;
        score.ScoredBy = CurrentUser.Name;
        score.ScoredAt = DateTime.UtcNow;
        _scores[brfId] = score;

        existing.Status = BrfStatus.Scored;
        existing.TotalScore = total;
        existing.UpdatedAt = DateTime.UtcNow;
        existing.History.Add(new BrfHistoryItem
        {
            Timestamp = DateTime.UtcNow,
            Actor = CurrentUser.Name,
            Action = $"Penilaian disimpan (Skor: {total:0.##})"
        });

        return Task.FromResult(ApiResult<BrfScore>.Success(score));
    }

    public Task<ApiResult<List<ScoreCriterion>>> GetCriteriaAsync(CancellationToken ct = default)
    {
        ct.ThrowIfCancellationRequested();
        return Task.FromResult(ApiResult<List<ScoreCriterion>>.Success(_criteria.OrderBy(static c => c.SortOrder).ToList()));
    }

    public Task<ApiResult<List<ScoreCriterion>>> SaveCriteriaAsync(List<ScoreCriterion> criteria, CancellationToken ct = default)
    {
        ct.ThrowIfCancellationRequested();

        if (!HasPermission(Permissions.CriteriaManage))
        {
            return Task.FromResult(ApiResult<List<ScoreCriterion>>.Failure(403, "Anda tidak memiliki izin mengelola kriteria."));
        }

        var activeWeight = criteria.Where(static c => c.IsActive).Sum(static c => c.Weight);
        if (activeWeight != 100m)
        {
            return Task.FromResult(ApiResult<List<ScoreCriterion>>.Failure(422, $"Total bobot kriteria aktif harus tepat 100% (saat ini {activeWeight}%)."));
        }

        _criteria.Clear();
        _criteria.AddRange(criteria);
        return Task.FromResult(ApiResult<List<ScoreCriterion>>.Success(_criteria.OrderBy(static c => c.SortOrder).ToList()));
    }

    public Task<ApiResult<List<RankingItem>>> GetRankingAsync(RankingQuery query, CancellationToken ct = default)
    {
        ct.ThrowIfCancellationRequested();

        if (!HasPermission(Permissions.RankingRead))
        {
            return Task.FromResult(ApiResult<List<RankingItem>>.Failure(403, "Anda tidak memiliki izin melihat ranking."));
        }

        var scored = _brfs.Where(static b => b.Status == BrfStatus.Scored && b.TotalScore.HasValue);

        if (query.Year.HasValue)
        {
            var year = query.Year.Value;
            scored = scored.Where(b => b.Estimation.TargetYear == year);
        }
        if (query.Quarter.HasValue)
        {
            var quarter = query.Quarter.Value;
            scored = scored.Where(b => b.Estimation.TargetQuarter == quarter);
        }
        if (!string.IsNullOrWhiteSpace(query.DepartmentId))
        {
            var dept = query.DepartmentId;
            scored = scored.Where(b => string.Equals(b.Department, dept, StringComparison.OrdinalIgnoreCase));
        }
        if (!string.IsNullOrWhiteSpace(query.RequestType))
        {
            var reqType = query.RequestType;
            scored = scored.Where(b => string.Equals(b.RequestType, reqType, StringComparison.OrdinalIgnoreCase));
        }

        var ordered = scored
            .OrderByDescending(static b => b.TotalScore ?? 0)
            .ThenBy(static b => b.FillDate)
            .ThenBy(static b => b.DocumentNumber)
            .Select(static (b, idx) => new RankingItem
            {
                Rank = idx + 1,
                BrfId = b.Id,
                DocumentNumber = b.DocumentNumber,
                Title = b.Title,
                Department = b.Department,
                RequestType = b.RequestType,
                TotalScore = b.TotalScore ?? 0,
                TargetQuarter = b.Estimation.TargetQuarter,
                TargetYear = b.Estimation.TargetYear,
                Category = b.Conclusion.Category
            })
            .ToList();

        return Task.FromResult(ApiResult<List<RankingItem>>.Success(ordered));
    }

    public async Task<ApiResult<byte[]>> GetPdfAsync(Guid id, CancellationToken ct = default)
    {
        ct.ThrowIfCancellationRequested();

        if (!HasPermission(Permissions.PdfExport))
        {
            return ApiResult<byte[]>.Failure(403, "Anda tidak memiliki izin mengekspor PDF.");
        }

        var brf = _brfs.FirstOrDefault(b => b.Id == id);
        if (brf is null)
        {
            return ApiResult<byte[]>.Failure(404, "Dokumen BRF tidak ditemukan.");
        }

        var lookupsRes = await GetLookupsAsync(ct);
        _scores.TryGetValue(id, out var score);
        var bytes = MockPdfBuilder.Build(brf, lookupsRes.Data, score);
        return ApiResult<byte[]>.Success(bytes);
    }
}
