using BrfOnline.Auth;
using BrfOnline.Models;
using BrfOnline.Services.Scoring;

namespace BrfOnline.Services.Api;

public sealed partial class MockBrfApiClient
{
    public async Task<ApiResult<BrfScore?>> GetScoreAsync(Guid brfId, CancellationToken ct = default)
    {
        await SimulateLatencyAsync(ct);
        _scores.TryGetValue(brfId, out var score);
        return ApiResult<BrfScore?>.Success(score);
    }

    public async Task<ApiResult<BrfScore>> SaveScoreAsync(Guid brfId, BrfScore score, CancellationToken ct = default)
    {
        await SimulateLatencyAsync(ct);

        if (!HasPermission(Permissions.ScoreWrite))
        {
            return ApiResult<BrfScore>.Failure(403, "Anda tidak memiliki izin memberikan skor.");
        }

        var existing = _brfs.FirstOrDefault(b => b.Id == brfId);
        if (existing is null)
        {
            return ApiResult<BrfScore>.Failure(404, "Dokumen BRF tidak ditemukan.");
        }

        if (existing.Status is not (BrfStatus.Reviewed or BrfStatus.Scored))
        {
            return ApiResult<BrfScore>.Failure(409, "Penilaian hanya dapat dilakukan pada status Reviewed atau Scored.");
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

        return ApiResult<BrfScore>.Success(score);
    }

    public async Task<ApiResult<List<ScoreCriterion>>> GetCriteriaAsync(CancellationToken ct = default)
    {
        await SimulateLatencyAsync(ct);
        return ApiResult<List<ScoreCriterion>>.Success(_criteria.OrderBy(c => c.SortOrder).ToList());
    }

    public async Task<ApiResult<List<ScoreCriterion>>> SaveCriteriaAsync(List<ScoreCriterion> criteria, CancellationToken ct = default)
    {
        await SimulateLatencyAsync(ct);

        if (!HasPermission(Permissions.CriteriaManage))
        {
            return ApiResult<List<ScoreCriterion>>.Failure(403, "Anda tidak memiliki izin mengelola kriteria.");
        }

        var activeWeight = criteria.Where(c => c.IsActive).Sum(c => c.Weight);
        if (activeWeight != 100m)
        {
            return ApiResult<List<ScoreCriterion>>.Failure(422, $"Total bobot kriteria aktif harus tepat 100% (saat ini {activeWeight}%).");
        }

        _criteria.Clear();
        _criteria.AddRange(criteria);
        return ApiResult<List<ScoreCriterion>>.Success(_criteria.OrderBy(c => c.SortOrder).ToList());
    }

    public async Task<ApiResult<List<RankingItem>>> GetRankingAsync(RankingQuery query, CancellationToken ct = default)
    {
        await SimulateLatencyAsync(ct);

        if (!HasPermission(Permissions.RankingRead))
        {
            return ApiResult<List<RankingItem>>.Failure(403, "Anda tidak memiliki izin melihat ranking.");
        }

        var scored = _brfs.Where(b => b.Status == BrfStatus.Scored && b.TotalScore.HasValue);

        if (query.Year.HasValue)
            scored = scored.Where(b => b.Estimation.TargetYear == query.Year.Value);
        if (query.Quarter.HasValue)
            scored = scored.Where(b => b.Estimation.TargetQuarter == query.Quarter.Value);
        if (!string.IsNullOrWhiteSpace(query.DepartmentId))
            scored = scored.Where(b => string.Equals(b.Department, query.DepartmentId, StringComparison.OrdinalIgnoreCase));
        if (!string.IsNullOrWhiteSpace(query.RequestType))
            scored = scored.Where(b => string.Equals(b.RequestType, query.RequestType, StringComparison.OrdinalIgnoreCase));

        var ordered = scored
            .OrderByDescending(b => b.TotalScore ?? 0)
            .ThenBy(b => b.FillDate)
            .ThenBy(b => b.DocumentNumber)
            .Select((b, idx) => new RankingItem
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

        return ApiResult<List<RankingItem>>.Success(ordered);
    }

    public async Task<ApiResult<byte[]>> GetPdfAsync(Guid id, CancellationToken ct = default)
    {
        await SimulateLatencyAsync(ct);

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

