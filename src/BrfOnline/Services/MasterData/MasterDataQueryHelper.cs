using BrfOnline.Dtos;
using Microsoft.EntityFrameworkCore;

namespace BrfOnline.Services.MasterData;

internal static class MasterDataQueryHelper
{
    internal static async Task<PagedResult<T>> ToPagedResultAsync<T>(
        IQueryable<T> query,
        int page,
        int pageSize,
        CancellationToken ct)
    {
        var safePage = Math.Max(1, page);
        var safeSize = Math.Clamp(pageSize, 1, 100);
        var total = await query.CountAsync(ct);
        var items = total == 0
            ? []
            : await query
                .Skip((safePage - 1) * safeSize)
                .Take(safeSize)
                .ToListAsync(ct);

        return new PagedResult<T>
        {
            Items = items,
            TotalCount = total,
            Page = safePage,
            PageSize = safeSize
        };
    }

    internal static string NormalizeCode(string code) => code.Trim().ToUpperInvariant();

    internal static string NormalizeEmail(string email) => email.Trim().ToLowerInvariant();

    internal static string? TrimOrNull(string? value)
        => string.IsNullOrWhiteSpace(value) ? null : value.Trim();
}
