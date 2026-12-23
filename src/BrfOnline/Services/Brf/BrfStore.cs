using System.Text.Json;
using BrfOnline.Auth;
using BrfOnline.Dtos;
using BrfOnline.Entities;
using BrfOnline.Services.Scoring;
using BrfOnline.Validation;
using Microsoft.Extensions.Logging;
using BrfModel = BrfOnline.Entities.Brf;

namespace BrfOnline.Services.Brf;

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
    private readonly SemaphoreSlim _lookupLock = new(1, 1);
    private readonly string? _webRootPath;
    private readonly ILogger<BrfStore>? _logger;
    private readonly List<BrfModel> _brfs;
    private readonly List<ScoreCriterion> _criteria;
    private readonly Dictionary<Guid, BrfScore> _scores = new();
    private volatile LookupData? _cachedLookups;
    private int _docSequence = 4;

    public BrfStore(IWebHostEnvironment? env = null, ILogger<BrfStore>? logger = null)
    {
        _webRootPath = env?.WebRootPath;
        _logger = logger;
        _criteria = SeedCriteria();
        _brfs = SeedBrfs();
        SeedScores();
    }

    private static bool HasPermission(MockUser user, string permission)
        => user.Permissions.Contains(permission);

    private static bool CanReadBrf(BrfModel brf, MockUser actor)
        => HasPermission(actor, Permissions.BrfReadAll) ||
           (HasPermission(actor, Permissions.BrfReadOwn) &&
            string.Equals(brf.FilledBy, actor.Name, StringComparison.OrdinalIgnoreCase));

    public async Task<ApiResult<LookupData>> GetLookupsAsync(CancellationToken ct = default)
    {
        var cached = _cachedLookups;
        if (cached is not null)
        {
            return ApiResult<LookupData>.Success(cached);
        }

        await _lookupLock.WaitAsync(ct);
        try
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
                            return ApiResult<LookupData>.Success(data);
                        }
                    }
                    catch (OperationCanceledException)
                    {
                        throw;
                    }
                    catch (Exception ex)
                    {
                        _logger?.LogWarning(ex, "Gagal membaca lookups.json di {FilePath}, menggunakan data fallback.", filePath);
                    }
                }
            }

            var fallback = CreateFallbackLookups();
            _cachedLookups = fallback;
            return ApiResult<LookupData>.Success(fallback);
        }
        finally
        {
            _lookupLock.Release();
        }
    }

    public ApiResult<BrfDashboardSummary> GetDashboardSummary(MockUser actor)
    {
        if (!HasPermission(actor, Permissions.BrfReadAll) && !HasPermission(actor, Permissions.BrfReadOwn))
        {
            return ApiResult<BrfDashboardSummary>.Failure(403, "Anda tidak memiliki izin untuk melihat ringkasan BRF.");
        }

        lock (_sync)
        {
            var canReadAll = HasPermission(actor, Permissions.BrfReadAll);
            var canReviewOrScore = HasPermission(actor, Permissions.ConclusionWrite) || HasPermission(actor, Permissions.ScoreWrite);

            IEnumerable<BrfModel> visible = canReadAll
                ? _brfs
                : _brfs.Where(b => string.Equals(b.FilledBy, actor.Name, StringComparison.OrdinalIgnoreCase));

            var totalCount = 0;
            var drafts = 0;
            var finals = 0;
            var reviewed = 0;
            var scored = 0;
            decimal scoreSum = 0;
            var scoreCount = 0;
            BrfModel? latest = null;
            var candidates = new List<BrfModel>();

            foreach (var item in visible)
            {
                totalCount++;
                candidates.Add(item);

                switch (item.Status)
                {
                    case BrfStatus.Draft: drafts++; break;
                    case BrfStatus.Final: finals++; break;
                    case BrfStatus.Reviewed: reviewed++; break;
                    case BrfStatus.Scored: scored++; break;
                }

                if (item.TotalScore.HasValue)
                {
                    scoreSum += item.TotalScore.Value;
                    scoreCount++;
                }

                if (latest is null || item.UpdatedAt > latest.UpdatedAt)
                {
                    latest = item;
                }
            }

            var topQuery = canReviewOrScore
                ? candidates
                    .OrderBy(static x => x.Status switch
                    {
                        BrfStatus.Final => 0,
                        BrfStatus.Reviewed => 1,
                        BrfStatus.Scored => 2,
                        _ => 3
                    })
                    .ThenByDescending(static x => x.UpdatedAt)
                : candidates.OrderByDescending(static x => x.UpdatedAt);

            var topItems = topQuery
                .Take(5)
                .Select(static x => new BrfDashboardSummaryItem
                {
                    Id = x.Id,
                    Title = x.Title,
                    Department = x.Department,
                    FillDate = x.FillDate,
                    Status = x.Status
                })
                .ToList();

            return ApiResult<BrfDashboardSummary>.Success(new BrfDashboardSummary
            {
                TotalCount = totalCount,
                DraftCount = drafts,
                FinalCount = finals,
                ReviewedCount = reviewed,
                ScoredCount = scored,
                AverageScore = scoreCount == 0 ? 0 : (int)Math.Round(scoreSum / scoreCount),
                LatestTitle = latest?.Title,
                LatestUpdatedAt = latest?.UpdatedAt,
                TopBrfs = topItems
            });
        }
    }

    public ApiResult<PagedResult<BrfModel>> GetBrfs(BrfListQuery query, MockUser actor)
    {
        if (!HasPermission(actor, Permissions.BrfReadAll) && !HasPermission(actor, Permissions.BrfReadOwn))
        {
            return ApiResult<PagedResult<BrfModel>>.Failure(403, "Anda tidak memiliki izin untuk melihat daftar BRF.");
        }

        lock (_sync)
        {
            IEnumerable<BrfModel> items = _brfs;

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
            var paged = new List<BrfModel>(count);
            for (var i = 0; i < count; i++)
            {
                paged.Add(MockBrfClone.Clone(materialized[startIndex + i]));
            }

            return ApiResult<PagedResult<BrfModel>>.Success(new PagedResult<BrfModel>
            {
                Items = paged,
                TotalCount = total,
                Page = page,
                PageSize = pageSize
            });
        }
    }

    public ApiResult<BrfModel> GetBrf(Guid id, MockUser actor)
    {
        lock (_sync)
        {
            var brf = _brfs.FirstOrDefault(b => b.Id == id);
            if (brf is null)
            {
                return ApiResult<BrfModel>.Failure(404, "Dokumen BRF tidak ditemukan.");
            }

            if (!CanReadBrf(brf, actor))
            {
                return ApiResult<BrfModel>.Failure(403, "Anda tidak memiliki akses ke dokumen BRF ini.");
            }

            return ApiResult<BrfModel>.Success(MockBrfClone.Clone(brf));
        }
    }

    public ApiResult<BrfModel> CreateBrf(BrfModel brf, MockUser actor)
    {
        if (!HasPermission(actor, Permissions.BrfCreate))
        {
            return ApiResult<BrfModel>.Failure(403, "Anda tidak memiliki izin membuat BRF.");
        }

        var draftResult = DraftValidator.Validate(brf);
        if (!draftResult.IsValid)
        {
            return ApiResult<BrfModel>.Failure(422, "Validasi draft gagal.", ValidationHelpers.ToErrorDictionary(draftResult));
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
            return ApiResult<BrfModel>.Success(MockBrfClone.Clone(created), 201);
        }
    }

    public ApiResult<BrfModel> UpdateBrf(Guid id, BrfModel brf, MockUser actor)
    {
        var draftResult = DraftValidator.Validate(brf);

        lock (_sync)
        {
            var existing = _brfs.FirstOrDefault(b => b.Id == id);
            if (existing is null)
            {
                return ApiResult<BrfModel>.Failure(404, "Dokumen BRF tidak ditemukan.");
            }

            if (!HasPermission(actor, Permissions.BrfEditOwn) ||
                !string.Equals(existing.FilledBy, actor.Name, StringComparison.OrdinalIgnoreCase))
            {
                return ApiResult<BrfModel>.Failure(403, "Anda tidak memiliki izin mengubah dokumen BRF ini.");
            }

            if (existing.Status != BrfStatus.Draft)
            {
                return ApiResult<BrfModel>.Failure(409, "Dokumen yang sudah difinalisasi tidak dapat diubah.");
            }

            if (!draftResult.IsValid)
            {
                return ApiResult<BrfModel>.Failure(422, "Validasi draft gagal.", ValidationHelpers.ToErrorDictionary(draftResult));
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

            return ApiResult<BrfModel>.Success(MockBrfClone.Clone(updated));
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

    public ApiResult<BrfModel> FinalizeBrf(Guid id, MockUser actor)
    {
        lock (_sync)
        {
            var existing = _brfs.FirstOrDefault(b => b.Id == id);
            if (existing is null)
            {
                return ApiResult<BrfModel>.Failure(404, "Dokumen BRF tidak ditemukan.");
            }

            if (!HasPermission(actor, Permissions.BrfFinalize) ||
                !string.Equals(existing.FilledBy, actor.Name, StringComparison.OrdinalIgnoreCase))
            {
                return ApiResult<BrfModel>.Failure(403, "Anda tidak memiliki izin memfinalisasi dokumen BRF ini.");
            }

            if (existing.Status != BrfStatus.Draft)
            {
                return ApiResult<BrfModel>.Failure(409, "Dokumen sudah pernah difinalisasi.");
            }

            var finalResult = FinalValidator.Validate(existing);
            if (!finalResult.IsValid)
            {
                return ApiResult<BrfModel>.Failure(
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

            return ApiResult<BrfModel>.Success(MockBrfClone.Clone(existing));
        }
    }

    public ApiResult<BrfModel> SaveConclusion(Guid id, Conclusion conclusion, MockUser actor)
    {
        if (!HasPermission(actor, Permissions.ConclusionWrite))
        {
            return ApiResult<BrfModel>.Failure(403, "Anda tidak memiliki izin menulis kesimpulan.");
        }

        var errors = new Dictionary<string, string[]>(StringComparer.OrdinalIgnoreCase);
        if (string.IsNullOrWhiteSpace(conclusion.Category))
        {
            errors["category"] = ["Kategori Requirement wajib dipilih."];
        }
        if (string.IsNullOrWhiteSpace(conclusion.Recommendation))
        {
            errors["recommendation"] = ["Rekomendasi wajib diisi."];
        }
        if (errors.Count > 0)
        {
            return ApiResult<BrfModel>.Failure(422, "Validasi kesimpulan gagal.", errors);
        }

        lock (_sync)
        {
            var existing = _brfs.FirstOrDefault(b => b.Id == id);
            if (existing is null)
            {
                return ApiResult<BrfModel>.Failure(404, "Dokumen BRF tidak ditemukan.");
            }

            if (existing.Status == BrfStatus.Draft)
            {
                return ApiResult<BrfModel>.Failure(409, "Dokumen masih Draft, belum dapat diulas.");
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

            return ApiResult<BrfModel>.Success(MockBrfClone.Clone(existing));
        }
    }

    public ApiResult<BrfScore?> GetScore(Guid brfId, MockUser actor)
    {
        lock (_sync)
        {
            var brf = _brfs.FirstOrDefault(b => b.Id == brfId);
            if (brf is null)
            {
                return ApiResult<BrfScore?>.Failure(404, "Dokumen BRF tidak ditemukan.");
            }

            if (!CanReadBrf(brf, actor))
            {
                return ApiResult<BrfScore?>.Failure(403, "Anda tidak memiliki akses ke penilaian dokumen BRF ini.");
            }

            _scores.TryGetValue(brfId, out var score);
            return ApiResult<BrfScore?>.Success(score is null ? null : MockBrfClone.CloneScore(score));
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

            var activeCriteria = _criteria
                .Where(static c => c.IsActive)
                .OrderBy(static c => c.SortOrder)
                .ToList();
            var submittedById = score.Entries.ToDictionary(static e => e.CriterionId);
            var normalizedEntries = new List<ScoreEntry>(activeCriteria.Count);

            foreach (var criterion in activeCriteria)
            {
                if (!submittedById.TryGetValue(criterion.Id, out var submitted))
                {
                    return ApiResult<BrfScore>.Failure(422, $"Kriteria \"{criterion.Name}\" wajib dinilai.");
                }

                var maxVal = criterion.Levels.Count > 0 ? criterion.Levels.Max(static l => l.Value) : 5;
                if (submitted.Value < 1 || submitted.Value > maxVal)
                {
                    return ApiResult<BrfScore>.Failure(422, $"Nilai kriteria \"{criterion.Name}\" harus antara 1 dan {maxVal}.");
                }

                normalizedEntries.Add(new ScoreEntry
                {
                    CriterionId = criterion.Id,
                    CriterionName = criterion.Name,
                    Weight = criterion.Weight,
                    MaxValue = maxVal,
                    Value = submitted.Value,
                    Note = submitted.Note
                });
            }

            var total = ScoreCalculator.CalculateTotal(normalizedEntries);
            var saved = new BrfScore
            {
                BrfId = brfId,
                TotalScore = total,
                ScoredBy = actor.Name,
                ScoredAt = DateTime.UtcNow,
                Note = score.Note,
                Entries = normalizedEntries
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

            return ApiResult<BrfScore>.Success(MockBrfClone.CloneScore(saved));
        }
    }

    public ApiResult<List<ScoreCriterion>> GetCriteria()
    {
        lock (_sync)
        {
            return ApiResult<List<ScoreCriterion>>.Success(
                _criteria.OrderBy(static c => c.SortOrder).Select(MockBrfClone.CloneCriterion).ToList());
        }
    }

    public ApiResult<List<ScoreCriterion>> SaveCriteria(List<ScoreCriterion> criteria, MockUser actor)
    {
        if (!HasPermission(actor, Permissions.CriteriaManage))
        {
            return ApiResult<List<ScoreCriterion>>.Failure(403, "Anda tidak memiliki izin mengelola kriteria.");
        }

        if (criteria.Count == 0)
        {
            return ApiResult<List<ScoreCriterion>>.Failure(422, "Minimal satu kriteria penilaian harus tersedia.");
        }

        var seenCodes = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        var seenIds = new HashSet<Guid>();
        foreach (var criterion in criteria)
        {
            if (criterion.Id == Guid.Empty || !seenIds.Add(criterion.Id))
            {
                return ApiResult<List<ScoreCriterion>>.Failure(422, "Setiap kriteria harus memiliki ID yang unik dan valid.");
            }
            if (string.IsNullOrWhiteSpace(criterion.Code) || !seenCodes.Add(criterion.Code.Trim()))
            {
                return ApiResult<List<ScoreCriterion>>.Failure(422, "Kode kriteria wajib diisi dan tidak boleh duplikat.");
            }
            if (string.IsNullOrWhiteSpace(criterion.Name))
            {
                return ApiResult<List<ScoreCriterion>>.Failure(422, $"Nama kriteria untuk kode \"{criterion.Code}\" wajib diisi.");
            }
            if (criterion.Weight < 0)
            {
                return ApiResult<List<ScoreCriterion>>.Failure(422, $"Bobot kriteria \"{criterion.Name}\" tidak boleh negatif.");
            }
            if (criterion.Levels.Count == 0 || criterion.Levels.Any(static l => l.Value <= 0 || string.IsNullOrWhiteSpace(l.Label)))
            {
                return ApiResult<List<ScoreCriterion>>.Failure(422, $"Skala level pada kriteria \"{criterion.Name}\" harus lengkap.");
            }
        }

        var activeWeight = criteria.Where(static c => c.IsActive).Sum(static c => c.Weight);
        if (activeWeight != 100m)
        {
            return ApiResult<List<ScoreCriterion>>.Failure(422, $"Total bobot kriteria aktif harus tepat 100% (saat ini {activeWeight}%).");
        }

        lock (_sync)
        {
            _criteria.Clear();
            _criteria.AddRange(criteria.Select(MockBrfClone.CloneCriterion));
            return ApiResult<List<ScoreCriterion>>.Success(
                _criteria.OrderBy(static c => c.SortOrder).Select(MockBrfClone.CloneCriterion).ToList());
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

    public async Task<ApiResult<PdfFileResult>> GetPdfFileAsync(Guid id, MockUser actor, CancellationToken ct = default)
    {
        if (!HasPermission(actor, Permissions.PdfExport))
        {
            return ApiResult<PdfFileResult>.Failure(403, "Anda tidak memiliki izin mengekspor PDF.");
        }

        BrfModel? brfSnapshot;
        BrfScore? scoreSnapshot;
        lock (_sync)
        {
            var brf = _brfs.FirstOrDefault(b => b.Id == id);
            if (brf is null)
            {
                return ApiResult<PdfFileResult>.Failure(404, "Dokumen BRF tidak ditemukan.");
            }
            if (!CanReadBrf(brf, actor))
            {
                return ApiResult<PdfFileResult>.Failure(403, "Anda tidak memiliki akses untuk mengekspor dokumen BRF ini.");
            }
            brfSnapshot = MockBrfClone.Clone(brf);
            _scores.TryGetValue(id, out var rawScore);
            scoreSnapshot = rawScore is null ? null : MockBrfClone.CloneScore(rawScore);
        }

        var lookupsRes = await GetLookupsAsync(ct);
        var bytes = MockPdfBuilder.Build(brfSnapshot, lookupsRes.Data, scoreSnapshot);
        var fileName = string.IsNullOrWhiteSpace(brfSnapshot.DocumentNumber)
            ? $"BRF-Draft-{id.ToString()[..8]}.pdf"
            : $"{brfSnapshot.DocumentNumber.Replace('/', '-')}.pdf";

        return ApiResult<PdfFileResult>.Success(new PdfFileResult(bytes, fileName));
    }

    public async Task<ApiResult<byte[]>> GetPdfAsync(Guid id, MockUser actor, CancellationToken ct = default)
    {
        var fileRes = await GetPdfFileAsync(id, actor, ct);
        if (!fileRes.IsSuccess || fileRes.Data is null)
        {
            return ApiResult<byte[]>.Failure(fileRes.StatusCode, fileRes.ErrorMessage ?? "Gagal mengekspor PDF.", fileRes.ValidationErrors);
        }

        return ApiResult<byte[]>.Success(fileRes.Data.Bytes);
    }
}
