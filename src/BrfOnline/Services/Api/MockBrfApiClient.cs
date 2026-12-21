using System.Net.Http.Json;
using BrfOnline.Auth;
using BrfOnline.Models;
using BrfOnline.Validation;

namespace BrfOnline.Services.Api;

public sealed partial class MockBrfApiClient : IBrfApiClient
{
    private static readonly BrfDraftValidator DraftValidator = new();
    private static readonly BrfFinalValidator FinalValidator = new();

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

    public Task<ApiResult<PagedResult<Brf>>> GetBrfsAsync(BrfListQuery query, CancellationToken ct = default)
    {
        ct.ThrowIfCancellationRequested();

        if (!HasPermission(Permissions.BrfReadAll) && !HasPermission(Permissions.BrfReadOwn))
        {
            return Task.FromResult(ApiResult<PagedResult<Brf>>.Failure(403, "Anda tidak memiliki izin untuk melihat daftar BRF."));
        }

        IEnumerable<Brf> items = _brfs;

        if (!HasPermission(Permissions.BrfReadAll))
        {
            var userName = CurrentUser.Name;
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

        return Task.FromResult(ApiResult<PagedResult<Brf>>.Success(new PagedResult<Brf>
        {
            Items = paged,
            TotalCount = total,
            Page = page,
            PageSize = pageSize
        }));
    }

    public Task<ApiResult<Brf>> GetBrfAsync(Guid id, CancellationToken ct = default)
    {
        ct.ThrowIfCancellationRequested();

        var brf = _brfs.FirstOrDefault(b => b.Id == id);
        if (brf is null)
        {
            return Task.FromResult(ApiResult<Brf>.Failure(404, "Dokumen BRF tidak ditemukan."));
        }

        if (!HasPermission(Permissions.BrfReadAll) &&
            (!HasPermission(Permissions.BrfReadOwn) || !string.Equals(brf.FilledBy, CurrentUser.Name, StringComparison.OrdinalIgnoreCase)))
        {
            return Task.FromResult(ApiResult<Brf>.Failure(403, "Anda tidak memiliki akses ke dokumen BRF ini."));
        }

        return Task.FromResult(ApiResult<Brf>.Success(MockBrfClone.Clone(brf)));
    }

    public Task<ApiResult<Brf>> CreateBrfAsync(Brf brf, CancellationToken ct = default)
    {
        ct.ThrowIfCancellationRequested();

        if (!HasPermission(Permissions.BrfCreate))
        {
            return Task.FromResult(ApiResult<Brf>.Failure(403, "Anda tidak memiliki izin membuat BRF."));
        }

        var draftResult = DraftValidator.Validate(brf);
        if (!draftResult.IsValid)
        {
            return Task.FromResult(ApiResult<Brf>.Failure(422, "Validasi draft gagal.", ValidationHelpers.ToErrorDictionary(draftResult)));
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
        return Task.FromResult(ApiResult<Brf>.Success(MockBrfClone.Clone(created), 201));
    }

    public Task<ApiResult<Brf>> UpdateBrfAsync(Guid id, Brf brf, CancellationToken ct = default)
    {
        ct.ThrowIfCancellationRequested();

        var existing = _brfs.FirstOrDefault(b => b.Id == id);
        if (existing is null)
        {
            return Task.FromResult(ApiResult<Brf>.Failure(404, "Dokumen BRF tidak ditemukan."));
        }

        if (!HasPermission(Permissions.BrfEditOwn) ||
            !string.Equals(existing.FilledBy, CurrentUser.Name, StringComparison.OrdinalIgnoreCase))
        {
            return Task.FromResult(ApiResult<Brf>.Failure(403, "Anda tidak memiliki izin mengubah dokumen BRF ini."));
        }

        if (existing.Status != BrfStatus.Draft)
        {
            return Task.FromResult(ApiResult<Brf>.Failure(409, "Dokumen yang sudah difinalisasi tidak dapat diubah."));
        }

        var draftResult = DraftValidator.Validate(brf);
        if (!draftResult.IsValid)
        {
            return Task.FromResult(ApiResult<Brf>.Failure(422, "Validasi draft gagal.", ValidationHelpers.ToErrorDictionary(draftResult)));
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

        return Task.FromResult(ApiResult<Brf>.Success(MockBrfClone.Clone(updated)));
    }

    public Task<ApiResult<bool>> DeleteBrfAsync(Guid id, CancellationToken ct = default)
    {
        ct.ThrowIfCancellationRequested();

        var existing = _brfs.FirstOrDefault(b => b.Id == id);
        if (existing is null)
        {
            return Task.FromResult(ApiResult<bool>.Failure(404, "Dokumen BRF tidak ditemukan."));
        }

        if (!HasPermission(Permissions.BrfDeleteOwn) ||
            !string.Equals(existing.FilledBy, CurrentUser.Name, StringComparison.OrdinalIgnoreCase))
        {
            return Task.FromResult(ApiResult<bool>.Failure(403, "Anda tidak memiliki izin menghapus dokumen BRF ini."));
        }

        if (existing.Status != BrfStatus.Draft)
        {
            return Task.FromResult(ApiResult<bool>.Failure(409, "Hanya dokumen berstatus Draft yang dapat dihapus."));
        }

        _brfs.Remove(existing);
        return Task.FromResult(ApiResult<bool>.Success(true));
    }

    public Task<ApiResult<Brf>> FinalizeBrfAsync(Guid id, CancellationToken ct = default)
    {
        ct.ThrowIfCancellationRequested();

        var existing = _brfs.FirstOrDefault(b => b.Id == id);
        if (existing is null)
        {
            return Task.FromResult(ApiResult<Brf>.Failure(404, "Dokumen BRF tidak ditemukan."));
        }

        if (!HasPermission(Permissions.BrfFinalize) ||
            !string.Equals(existing.FilledBy, CurrentUser.Name, StringComparison.OrdinalIgnoreCase))
        {
            return Task.FromResult(ApiResult<Brf>.Failure(403, "Anda tidak memiliki izin memfinalisasi dokumen BRF ini."));
        }

        if (existing.Status != BrfStatus.Draft)
        {
            return Task.FromResult(ApiResult<Brf>.Failure(409, "Dokumen sudah pernah difinalisasi."));
        }

        var finalResult = FinalValidator.Validate(existing);
        if (!finalResult.IsValid)
        {
            return Task.FromResult(ApiResult<Brf>.Failure(
                422,
                "Dokumen belum lengkap. Periksa kembali isian yang ditandai merah.",
                ValidationHelpers.ToErrorDictionary(finalResult)));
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

        return Task.FromResult(ApiResult<Brf>.Success(MockBrfClone.Clone(existing)));
    }

    public Task<ApiResult<Brf>> SaveConclusionAsync(Guid id, Conclusion conclusion, CancellationToken ct = default)
    {
        ct.ThrowIfCancellationRequested();

        if (!HasPermission(Permissions.ConclusionWrite))
        {
            return Task.FromResult(ApiResult<Brf>.Failure(403, "Anda tidak memiliki izin menulis kesimpulan."));
        }

        var existing = _brfs.FirstOrDefault(b => b.Id == id);
        if (existing is null)
        {
            return Task.FromResult(ApiResult<Brf>.Failure(404, "Dokumen BRF tidak ditemukan."));
        }

        if (existing.Status == BrfStatus.Draft)
        {
            return Task.FromResult(ApiResult<Brf>.Failure(409, "Dokumen masih Draft, belum dapat diulas."));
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

        return Task.FromResult(ApiResult<Brf>.Success(MockBrfClone.Clone(existing)));
    }
}
