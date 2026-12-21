using System.Net.Http.Json;
using BrfOnline.Auth;
using BrfOnline.Models;
using BrfOnline.Services.Scoring;
using BrfOnline.Validation;

namespace BrfOnline.Services.Api;

public sealed partial class MockBrfApiClient : IBrfApiClient
{
    private readonly HttpClient _http;
    private readonly MockAuthenticationStateProvider _auth;
    private readonly List<Brf> _brfs;
    private readonly List<ScoreCriterion> _criteria;
    private readonly Dictionary<Guid, BrfScore> _scores = new();
    private LookupData? _cachedLookups;
    private int _docSequence = 4;

    public MockBrfApiClient(HttpClient http, MockAuthenticationStateProvider auth)
    {
        _http = http;
        _auth = auth;
        _criteria = SeedCriteria();
        _brfs = SeedBrfs();
        SeedScores();
    }

    private MockUser CurrentUser => _auth.CurrentUser;
    private bool HasPermission(string permission) => CurrentUser.Permissions.Contains(permission);

    private static Task SimulateLatencyAsync(CancellationToken ct)
        => Task.Delay(Random.Shared.Next(300, 550), ct);

    public async Task<ApiResult<LookupData>> GetLookupsAsync(CancellationToken ct = default)
    {
        if (_cachedLookups is not null)
        {
            return ApiResult<LookupData>.Success(_cachedLookups);
        }

        try
        {
            var data = await _http.GetFromJsonAsync<LookupData>("config/lookups.json", ct);
            _cachedLookups = data ?? CreateFallbackLookups();
            return ApiResult<LookupData>.Success(_cachedLookups);
        }
        catch
        {
            _cachedLookups = CreateFallbackLookups();
            return ApiResult<LookupData>.Success(_cachedLookups);
        }
    }

    public async Task<ApiResult<PagedResult<Brf>>> GetBrfsAsync(BrfListQuery query, CancellationToken ct = default)
    {
        await SimulateLatencyAsync(ct);

        if (!HasPermission(Permissions.BrfReadAll) && !HasPermission(Permissions.BrfReadOwn))
        {
            return ApiResult<PagedResult<Brf>>.Failure(403, "Anda tidak memiliki izin untuk melihat daftar BRF.");
        }

        IEnumerable<Brf> items = _brfs;

        if (!HasPermission(Permissions.BrfReadAll))
        {
            items = items.Where(b => string.Equals(b.FilledBy, CurrentUser.Name, StringComparison.OrdinalIgnoreCase));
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
            items = items.Where(b => b.Status == query.Status.Value);
        }

        if (!string.IsNullOrWhiteSpace(query.DepartmentId))
        {
            items = items.Where(b => string.Equals(b.Department, query.DepartmentId, StringComparison.OrdinalIgnoreCase));
        }

        if (!string.IsNullOrWhiteSpace(query.RequestType))
        {
            items = items.Where(b => string.Equals(b.RequestType, query.RequestType, StringComparison.OrdinalIgnoreCase));
        }

        if (query.Year.HasValue)
        {
            items = items.Where(b => b.FillDate.Year == query.Year.Value);
        }

        var desc = string.Equals(query.SortDir, "desc", StringComparison.OrdinalIgnoreCase);
        items = (query.SortBy?.ToLowerInvariant()) switch
        {
            "documentnumber" => desc ? items.OrderByDescending(b => b.DocumentNumber) : items.OrderBy(b => b.DocumentNumber),
            "title" => desc ? items.OrderByDescending(b => b.Title) : items.OrderBy(b => b.Title),
            "status" => desc ? items.OrderByDescending(b => b.Status) : items.OrderBy(b => b.Status),
            "filldate" => desc ? items.OrderByDescending(b => b.FillDate) : items.OrderBy(b => b.FillDate),
            "score" => desc ? items.OrderByDescending(b => b.TotalScore ?? -1) : items.OrderBy(b => b.TotalScore ?? -1),
            _ => desc ? items.OrderByDescending(b => b.UpdatedAt) : items.OrderBy(b => b.UpdatedAt)
        };

        var total = items.Count();
        var page = Math.Max(1, query.Page);
        var pageSize = Math.Clamp(query.PageSize, 1, 100);
        var paged = items.Skip((page - 1) * pageSize).Take(pageSize).Select(MockBrfClone.Clone).ToList();

        return ApiResult<PagedResult<Brf>>.Success(new PagedResult<Brf>
        {
            Items = paged,
            TotalCount = total,
            Page = page,
            PageSize = pageSize
        });
    }

    public async Task<ApiResult<Brf>> GetBrfAsync(Guid id, CancellationToken ct = default)
    {
        await SimulateLatencyAsync(ct);

        var brf = _brfs.FirstOrDefault(b => b.Id == id);
        if (brf is null)
        {
            return ApiResult<Brf>.Failure(404, "Dokumen BRF tidak ditemukan.");
        }

        if (!HasPermission(Permissions.BrfReadAll) &&
            (!HasPermission(Permissions.BrfReadOwn) || !string.Equals(brf.FilledBy, CurrentUser.Name, StringComparison.OrdinalIgnoreCase)))
        {
            return ApiResult<Brf>.Failure(403, "Anda tidak memiliki akses ke dokumen BRF ini.");
        }

        return ApiResult<Brf>.Success(MockBrfClone.Clone(brf));
    }

    public async Task<ApiResult<Brf>> CreateBrfAsync(Brf brf, CancellationToken ct = default)
    {
        await SimulateLatencyAsync(ct);

        if (!HasPermission(Permissions.BrfCreate))
        {
            return ApiResult<Brf>.Failure(403, "Anda tidak memiliki izin membuat BRF.");
        }

        var draftResult = new BrfDraftValidator().Validate(brf);
        if (!draftResult.IsValid)
        {
            return ApiResult<Brf>.Failure(422, "Validasi draft gagal.", ValidationHelpers.ToErrorDictionary(draftResult));
        }

        var created = MockBrfClone.Clone(brf);
        created.Id = Guid.NewGuid();
        created.Status = BrfStatus.Draft;
        created.DocumentNumber = null;
        created.FilledBy = CurrentUser.Name;
        created.UpdatedAt = DateTime.UtcNow;
        created.History.Add(new BrfHistoryItem
        {
            Timestamp = DateTime.UtcNow,
            Actor = CurrentUser.Name,
            Action = "Draft dibuat"
        });

        _brfs.Insert(0, created);
        return ApiResult<Brf>.Success(MockBrfClone.Clone(created), 201);
    }

    public async Task<ApiResult<Brf>> UpdateBrfAsync(Guid id, Brf brf, CancellationToken ct = default)
    {
        await SimulateLatencyAsync(ct);

        var existing = _brfs.FirstOrDefault(b => b.Id == id);
        if (existing is null)
        {
            return ApiResult<Brf>.Failure(404, "Dokumen BRF tidak ditemukan.");
        }

        if (!HasPermission(Permissions.BrfEditOwn) ||
            !string.Equals(existing.FilledBy, CurrentUser.Name, StringComparison.OrdinalIgnoreCase))
        {
            return ApiResult<Brf>.Failure(403, "Anda tidak memiliki izin mengubah dokumen BRF ini.");
        }

        if (existing.Status != BrfStatus.Draft)
        {
            return ApiResult<Brf>.Failure(409, "Dokumen yang sudah difinalisasi tidak dapat diubah.");
        }

        var draftResult = new BrfDraftValidator().Validate(brf);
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
            Actor = CurrentUser.Name,
            Action = "Draft diperbarui"
        }];

        var idx = _brfs.IndexOf(existing);
        _brfs[idx] = updated;

        return ApiResult<Brf>.Success(MockBrfClone.Clone(updated));
    }

    public async Task<ApiResult<bool>> DeleteBrfAsync(Guid id, CancellationToken ct = default)
    {
        await SimulateLatencyAsync(ct);

        var existing = _brfs.FirstOrDefault(b => b.Id == id);
        if (existing is null)
        {
            return ApiResult<bool>.Failure(404, "Dokumen BRF tidak ditemukan.");
        }

        if (!HasPermission(Permissions.BrfDeleteOwn) ||
            !string.Equals(existing.FilledBy, CurrentUser.Name, StringComparison.OrdinalIgnoreCase))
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

    public async Task<ApiResult<Brf>> FinalizeBrfAsync(Guid id, CancellationToken ct = default)
    {
        await SimulateLatencyAsync(ct);

        var existing = _brfs.FirstOrDefault(b => b.Id == id);
        if (existing is null)
        {
            return ApiResult<Brf>.Failure(404, "Dokumen BRF tidak ditemukan.");
        }

        if (!HasPermission(Permissions.BrfFinalize) ||
            !string.Equals(existing.FilledBy, CurrentUser.Name, StringComparison.OrdinalIgnoreCase))
        {
            return ApiResult<Brf>.Failure(403, "Anda tidak memiliki izin memfinalisasi dokumen BRF ini.");
        }

        if (existing.Status != BrfStatus.Draft)
        {
            return ApiResult<Brf>.Failure(409, "Dokumen sudah pernah difinalisasi.");
        }

        var finalResult = new BrfFinalValidator().Validate(existing);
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
            Actor = CurrentUser.Name,
            Action = $"Difinalisasi ({existing.DocumentNumber})"
        });

        return ApiResult<Brf>.Success(MockBrfClone.Clone(existing));
    }

    public async Task<ApiResult<Brf>> SaveConclusionAsync(Guid id, Conclusion conclusion, CancellationToken ct = default)
    {
        await SimulateLatencyAsync(ct);

        if (!HasPermission(Permissions.ConclusionWrite))
        {
            return ApiResult<Brf>.Failure(403, "Anda tidak memiliki izin menulis kesimpulan.");
        }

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
            Actor = CurrentUser.Name,
            Action = "Kesimpulan & Rekomendasi disimpan"
        });

        return ApiResult<Brf>.Success(MockBrfClone.Clone(existing));
    }


}


