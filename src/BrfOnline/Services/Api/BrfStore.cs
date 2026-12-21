using System.Text.Json;
using BrfOnline.Auth;
using BrfOnline.Models;
using BrfOnline.Services.Scoring;
using BrfOnline.Validation;

namespace BrfOnline.Services.Api;

/// <summary>
/// Thread-safe Singleton repository/domain store di sisi server .NET.
/// Dipakai bersama oleh ASP.NET Core MVC Controllers dan Interactive Views.
/// </summary>
public sealed partial class BrfStore
{
    private static readonly BrfDraftValidator DraftValidator = new();
    private static readonly BrfFinalValidator FinalValidator = new();
    private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web);

    private readonly Lock _sync = new();
    private readonly string? _webRootPath;
    private readonly List<Brf> _brfs;
    private readonly List<ScoreCriterion> _criteria;
    private readonly Dictionary<Guid, BrfScore> _scores = new();
    private LookupData? _cachedLookups;
    private int _docSequence = 4;

    public BrfStore(IWebHostEnvironment? env = null)
    {
        _webRootPath = env?.WebRootPath;
        _criteria = SeedCriteria();
        _brfs = SeedBrfs();
        SeedScores();
    }

    private static bool HasPermission(MockUser user, string permission)
        => user.Permissions.Contains(permission);

    public async Task<ApiResult<LookupData>> GetLookupsAsync(CancellationToken ct = default)
    {
        if (_cachedLookups is not null)
        {
            return ApiResult<LookupData>.Success(_cachedLookups);
        }

        if (!string.IsNullOrEmpty(_webRootPath))
        {
            var filePath = Path.Combine(_webRootPath, "config", "lookups.json");
            if (File.Exists(filePath))
            {
                try
                {
                    await using var stream = File.OpenRead(filePath);
                    var data = await JsonSerializer.DeserializeAsync<LookupData>(stream, JsonOptions, ct);
                    if (data is not null)
                    {
                        _cachedLookups = data;
                        return ApiResult<LookupData>.Success(_cachedLookups);
                    }
                }
                catch
                {
                    // Fallback ke data default di bawah
                }
            }
        }

        _cachedLookups = CreateFallbackLookups();
        return ApiResult<LookupData>.Success(_cachedLookups);
    }

    public ApiResult<PagedResult<Brf>> GetBrfs(BrfListQuery query, MockUser actor)
    {
        if (!HasPermission(actor, Permissions.BrfReadAll) && !HasPermission(actor, Permissions.BrfReadOwn))
        {
            return ApiResult<PagedResult<Brf>>.Failure(403, "Anda tidak memiliki izin untuk melihat daftar BRF.");
        }

        lock (_sync)
        {
            IEnumerable<Brf> items = _brfs;

            if (!HasPermission(actor, Permissions.BrfReadAll))
            {
                var userName = actor.Name;
                items = items.Where(b => string.Equals(b.FilledBy, userName, StringComparison.OrdinalIgnoreCase));
            }

            if (!string.IsNullOrWhiteSpace(query.Search))
            {
                var s = query.Search.Trim();
                items = items.Where(b =>
                    b.Title.Contains(s, StringComparison.OrdinalIgnoreCase) ||
                    (b.DocumentNumber?.Contains(s, StringComparison.OrdinalIgnoreCase) ?? false) ||
                    b.FilledBy.Contains(s, StringComparison.OrdinalIgnoreCase));
            }

            if (query.Status.HasValue)
            {
                var status = query.Status.Value;
                items = items.Where(b => b.Status == status);
            }

            if (!string.IsNullOrWhiteSpace(query.DepartmentId))
            {
                var dept = query.DepartmentId;
                items = items.Where(b => string.Equals(b.Department, dept, StringComparison.OrdinalIgnoreCase));
            }

            if (!string.IsNullOrWhiteSpace(query.RequestType))
            {
                var reqType = query.RequestType;
                items = items.Where(b => string.Equals(b.RequestType, reqType, StringComparison.OrdinalIgnoreCase));
            }

            if (query.Year.HasValue)
            {
                var year = query.Year.Value;
                items = items.Where(b => b.FillDate.Year == year);
            }

            var desc = string.Equals(query.SortDir, "desc", StringComparison.OrdinalIgnoreCase);
            items = (query.SortBy?.ToLowerInvariant()) switch
            {
                "documentnumber" => desc ? items.OrderByDescending(static b => b.DocumentNumber) : items.OrderBy(static b => b.DocumentNumber),
                "title" => desc ? items.OrderByDescending(static b => b.Title) : items.OrderBy(static b => b.Title),
                "status" => desc ? items.OrderByDescending(static b => b.Status) : items.OrderBy(static b => b.Status),
                "filldate" => desc ? items.OrderByDescending(static b => b.FillDate) : items.OrderBy(static b => b.FillDate),
                "score" => desc ? items.OrderByDescending(static b => b.TotalScore ?? -1) : items.OrderBy(static b => b.TotalScore ?? -1),
                _ => desc ? items.OrderByDescending(static b => b.UpdatedAt) : items.OrderBy(static b => b.UpdatedAt)
            };

            var materialized = items.ToList();
            var total = materialized.Count;
            var page = Math.Max(1, query.Page);
            var pageSize = Math.Clamp(query.PageSize, 1, 100);
            var startIndex = (page - 1) * pageSize;
            var count = Math.Clamp(total - startIndex, 0, pageSize);
            var paged = new List<Brf>(count);
            for (var i = 0; i < count; i++)
            {
                paged.Add(MockBrfClone.Clone(materialized[startIndex + i]));
            }

            return ApiResult<PagedResult<Brf>>.Success(new PagedResult<Brf>
            {
                Items = paged,
                TotalCount = total,
                Page = page,
                PageSize = pageSize
            });
        }
    }

    public ApiResult<Brf> GetBrf(Guid id, MockUser actor)
    {
        lock (_sync)
        {
            var brf = _brfs.FirstOrDefault(b => b.Id == id);
            if (brf is null)
            {
                return ApiResult<Brf>.Failure(404, "Dokumen BRF tidak ditemukan.");
            }

            if (!HasPermission(actor, Permissions.BrfReadAll) &&
                (!HasPermission(actor, Permissions.BrfReadOwn) || !string.Equals(brf.FilledBy, actor.Name, StringComparison.OrdinalIgnoreCase)))
            {
                return ApiResult<Brf>.Failure(403, "Anda tidak memiliki akses ke dokumen BRF ini.");
            }

            return ApiResult<Brf>.Success(MockBrfClone.Clone(brf));
        }
    }

    public ApiResult<Brf> CreateBrf(Brf brf, MockUser actor)
    {
        if (!HasPermission(actor, Permissions.BrfCreate))
        {
            return ApiResult<Brf>.Failure(403, "Anda tidak memiliki izin membuat BRF.");
        }

        var draftResult = DraftValidator.Validate(brf);
        if (!draftResult.IsValid)
        {
            return ApiResult<Brf>.Failure(422, "Validasi draft gagal.", ValidationHelpers.ToErrorDictionary(draftResult));
        }

        lock (_sync)
        {
            var created = MockBrfClone.Clone(brf);
            created.Id = Guid.NewGuid();
            created.Status = BrfStatus.Draft;
            created.DocumentNumber = null;
            created.FilledBy = actor.Name;
            created.UpdatedAt = DateTime.UtcNow;
            created.History.Add(new BrfHistoryItem
            {
                Timestamp = DateTime.UtcNow,
                Actor = actor.Name,
                Action = "Draft dibuat"
            });

            _brfs.Insert(0, created);
            return ApiResult<Brf>.Success(MockBrfClone.Clone(created), 201);
        }
    }

    public ApiResult<Brf> UpdateBrf(Guid id, Brf brf, MockUser actor)
    {
        var draftResult = DraftValidator.Validate(brf);

        lock (_sync)
        {
            var existing = _brfs.FirstOrDefault(b => b.Id == id);
            if (existing is null)
            {
                return ApiResult<Brf>.Failure(404, "Dokumen BRF tidak ditemukan.");
            }

            if (!HasPermission(actor, Permissions.BrfEditOwn) ||
                !string.Equals(existing.FilledBy, actor.Name, StringComparison.OrdinalIgnoreCase))
            {
                return ApiResult<Brf>.Failure(403, "Anda tidak memiliki izin mengubah dokumen BRF ini.");
            }

            if (existing.Status != BrfStatus.Draft)
            {
                return ApiResult<Brf>.Failure(409, "Dokumen yang sudah difinalisasi tidak dapat diubah.");
            }

            if (!draftResult.IsValid)
            {
                return ApiResult<Brf>.Failure(422, "Validasi draft gagal.", ValidationHelpers.ToErrorDictionary(draftResult));
            }

            var updated = MockBrfClone.Clone(brf);
            updated.Id = existing.Id;
            updated.Status = BrfStatus.Draft;
            updated.DocumentNumber = null;
            updated.FilledBy = existing.FilledBy;
            updated.UpdatedAt = DateTime.UtcNow;
            updated.History = [..existing.History, new BrfHistoryItem
            {
                Timestamp = DateTime.UtcNow,
                Actor = actor.Name,
                Action = "Draft diperbarui"
            }];

            var idx = _brfs.IndexOf(existing);
            _brfs[idx] = updated;

            return ApiResult<Brf>.Success(MockBrfClone.Clone(updated));
        }
    }

    public ApiResult<bool> DeleteBrf(Guid id, MockUser actor)
    {
        lock (_sync)
        {
            var existing = _brfs.FirstOrDefault(b => b.Id == id);
            if (existing is null)
            {
                return ApiResult<bool>.Failure(404, "Dokumen BRF tidak ditemukan.");
            }

            if (!HasPermission(actor, Permissions.BrfDeleteOwn) ||
                !string.Equals(existing.FilledBy, actor.Name, StringComparison.OrdinalIgnoreCase))
            {
                return ApiResult<bool>.Failure(403, "Anda tidak memiliki izin menghapus dokumen BRF ini.");
            }

            if (existing.Status != BrfStatus.Draft)
            {
                return ApiResult<bool>.Failure(409, "Hanya dokumen berstatus Draft yang dapat dihapus.");
            }

            _brfs.Remove(existing);
            return ApiResult<bool>.Success(true);
        }
    }

    public ApiResult<Brf> FinalizeBrf(Guid id, MockUser actor)
    {
        lock (_sync)
        {
            var existing = _brfs.FirstOrDefault(b => b.Id == id);
            if (existing is null)
            {
                return ApiResult<Brf>.Failure(404, "Dokumen BRF tidak ditemukan.");
            }

            if (!HasPermission(actor, Permissions.BrfFinalize) ||
                !string.Equals(existing.FilledBy, actor.Name, StringComparison.OrdinalIgnoreCase))
            {
                return ApiResult<Brf>.Failure(403, "Anda tidak memiliki izin memfinalisasi dokumen BRF ini.");
            }

            if (existing.Status != BrfStatus.Draft)
            {
                return ApiResult<Brf>.Failure(409, "Dokumen sudah pernah difinalisasi.");
            }

            var finalResult = FinalValidator.Validate(existing);
            if (!finalResult.IsValid)
            {
                return ApiResult<Brf>.Failure(
                    422,
                    "Dokumen belum lengkap. Periksa kembali isian yang ditandai merah.",
                    ValidationHelpers.ToErrorDictionary(finalResult));
            }

            _docSequence++;
            existing.Status = BrfStatus.Final;
            existing.DocumentNumber = $"BRF/{existing.FillDate.Year}/{_docSequence:D4}";
            existing.UpdatedAt = DateTime.UtcNow;
            existing.History.Add(new BrfHistoryItem
            {
                Timestamp = DateTime.UtcNow,
                Actor = actor.Name,
                Action = $"Difinalisasi ({existing.DocumentNumber})"
            });

            return ApiResult<Brf>.Success(MockBrfClone.Clone(existing));
        }
    }

    public ApiResult<Brf> SaveConclusion(Guid id, Conclusion conclusion, MockUser actor)
    {
        if (!HasPermission(actor, Permissions.ConclusionWrite))
        {
            return ApiResult<Brf>.Failure(403, "Anda tidak memiliki izin menulis kesimpulan.");
        }

        lock (_sync)
        {
            var existing = _brfs.FirstOrDefault(b => b.Id == id);
            if (existing is null)
            {
                return ApiResult<Brf>.Failure(404, "Dokumen BRF tidak ditemukan.");
            }

            if (existing.Status == BrfStatus.Draft)
            {
                return ApiResult<Brf>.Failure(409, "Dokumen masih Draft, belum dapat diulas.");
            }

            existing.Conclusion = new Conclusion
            {
                Category = conclusion.Category,
                CategoryNote = conclusion.CategoryNote,
                Recommendation = conclusion.Recommendation
            };
            if (existing.Status == BrfStatus.Final)
            {
                existing.Status = BrfStatus.Reviewed;
            }
            existing.UpdatedAt = DateTime.UtcNow;
            existing.History.Add(new BrfHistoryItem
            {
                Timestamp = DateTime.UtcNow,
                Actor = actor.Name,
                Action = "Kesimpulan & Rekomendasi disimpan"
            });

            return ApiResult<Brf>.Success(MockBrfClone.Clone(existing));
        }
    }

    public ApiResult<BrfScore?> GetScore(Guid brfId)
    {
        lock (_sync)
        {
            _scores.TryGetValue(brfId, out var score);
            return ApiResult<BrfScore?>.Success(score);
        }
    }

    public ApiResult<BrfScore> SaveScore(Guid brfId, BrfScore score, MockUser actor)
    {
        if (!HasPermission(actor, Permissions.ScoreWrite))
        {
            return ApiResult<BrfScore>.Failure(403, "Anda tidak memiliki izin memberikan skor.");
        }

        lock (_sync)
        {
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
            var saved = new BrfScore
            {
                BrfId = brfId,
                TotalScore = total,
                ScoredBy = actor.Name,
                ScoredAt = DateTime.UtcNow,
                Note = score.Note,
                Entries = score.Entries.Select(static e => new ScoreEntry
                {
                    CriterionId = e.CriterionId,
                    CriterionName = e.CriterionName,
                    Weight = e.Weight,
                    MaxValue = e.MaxValue,
                    Value = e.Value,
                    Note = e.Note
                }).ToList()
            };
            _scores[brfId] = saved;

            existing.Status = BrfStatus.Scored;
            existing.TotalScore = total;
            existing.UpdatedAt = DateTime.UtcNow;
            existing.History.Add(new BrfHistoryItem
            {
                Timestamp = DateTime.UtcNow,
                Actor = actor.Name,
                Action = $"Penilaian disimpan (Skor: {total:0.##})"
            });

            return ApiResult<BrfScore>.Success(saved);
        }
    }

    public ApiResult<List<ScoreCriterion>> GetCriteria()
    {
        lock (_sync)
        {
            return ApiResult<List<ScoreCriterion>>.Success(_criteria.OrderBy(static c => c.SortOrder).ToList());
        }
    }

    public ApiResult<List<ScoreCriterion>> SaveCriteria(List<ScoreCriterion> criteria, MockUser actor)
    {
        if (!HasPermission(actor, Permissions.CriteriaManage))
        {
            return ApiResult<List<ScoreCriterion>>.Failure(403, "Anda tidak memiliki izin mengelola kriteria.");
        }

        var activeWeight = criteria.Where(static c => c.IsActive).Sum(static c => c.Weight);
        if (activeWeight != 100m)
        {
            return ApiResult<List<ScoreCriterion>>.Failure(422, $"Total bobot kriteria aktif harus tepat 100% (saat ini {activeWeight}%).");
        }

        lock (_sync)
        {
            _criteria.Clear();
            _criteria.AddRange(criteria);
            return ApiResult<List<ScoreCriterion>>.Success(_criteria.OrderBy(static c => c.SortOrder).ToList());
        }
    }

    public ApiResult<List<RankingItem>> GetRanking(RankingQuery query, MockUser actor)
    {
        if (!HasPermission(actor, Permissions.RankingRead))
        {
            return ApiResult<List<RankingItem>>.Failure(403, "Anda tidak memiliki izin melihat ranking.");
        }

        lock (_sync)
        {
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

            return ApiResult<List<RankingItem>>.Success(ordered);
        }
    }

    public async Task<ApiResult<byte[]>> GetPdfAsync(Guid id, MockUser actor, CancellationToken ct = default)
    {
        if (!HasPermission(actor, Permissions.PdfExport))
        {
            return ApiResult<byte[]>.Failure(403, "Anda tidak memiliki izin mengekspor PDF.");
        }

        Brf? brfSnapshot;
        BrfScore? scoreSnapshot;
        lock (_sync)
        {
            var brf = _brfs.FirstOrDefault(b => b.Id == id);
            if (brf is null)
            {
                return ApiResult<byte[]>.Failure(404, "Dokumen BRF tidak ditemukan.");
            }
            brfSnapshot = MockBrfClone.Clone(brf);
            _scores.TryGetValue(id, out scoreSnapshot);
        }

        var lookupsRes = await GetLookupsAsync(ct);
        var bytes = MockPdfBuilder.Build(brfSnapshot, lookupsRes.Data, scoreSnapshot);
        return ApiResult<byte[]>.Success(bytes);
    }
}
