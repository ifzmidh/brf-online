using System.Collections.Concurrent;

namespace BrfOnline.Components.Ui;

public static class UiHelpers
{
    private const int MaxCacheEntries = 512;

    private static readonly ConcurrentDictionary<string, string> Cache = new(StringComparer.Ordinal);

    private static readonly string[] ConflictPrefixes =
    [
        "bg-", "text-", "border-", "rounded-", "p-", "px-", "py-", "pt-", "pb-", "pl-", "pr-",
        "m-", "mx-", "my-", "mt-", "mb-", "ml-", "mr-", "w-", "h-", "min-w-", "min-h-", "max-w-",
        "gap-", "space-x-", "space-y-", "font-", "shadow-", "ring-"
    ];

    public static string Cn(string? a, string? b)
    {
        if (string.IsNullOrWhiteSpace(a)) return b ?? string.Empty;
        if (string.IsNullOrWhiteSpace(b)) return a;
        return MergeCached($"{a} {b}");
    }

    public static string Cn(string? a, string? b, string? c)
    {
        if (string.IsNullOrWhiteSpace(c)) return Cn(a, b);
        if (string.IsNullOrWhiteSpace(b)) return Cn(a, c);
        if (string.IsNullOrWhiteSpace(a)) return Cn(b, c);
        return MergeCached($"{a} {b} {c}");
    }

    public static string Cn(string? a, string? b, string? c, string? d)
    {
        if (string.IsNullOrWhiteSpace(d)) return Cn(a, b, c);
        if (string.IsNullOrWhiteSpace(c)) return Cn(a, b, d);
        if (string.IsNullOrWhiteSpace(b)) return Cn(a, c, d);
        if (string.IsNullOrWhiteSpace(a)) return Cn(b, c, d);
        return MergeCached($"{a} {b} {c} {d}");
    }

    /// <summary>
    /// Menggabungkan daftar class CSS dan mengutamakan class terakhir jika ada utilitas yang bentrok.
    /// </summary>
    public static string Cn(params string?[] classes)
    {
        if (classes.Length == 0) return string.Empty;

        string? single = null;
        var count = 0;
        for (var i = 0; i < classes.Length; i++)
        {
            if (!string.IsNullOrWhiteSpace(classes[i]))
            {
                single = classes[i];
                count++;
            }
        }

        if (count == 0) return string.Empty;
        if (count == 1) return single!;

        return MergeCached(string.Join(' ', classes.Where(static c => !string.IsNullOrWhiteSpace(c))));
    }

    private static string MergeCached(string combined)
    {
        if (Cache.TryGetValue(combined, out var cached))
        {
            return cached;
        }

        var merged = MergeTokens(combined);
        if (Cache.Count >= MaxCacheEntries)
        {
            Cache.Clear();
        }
        Cache[combined] = merged;
        return merged;
    }

    private static string MergeTokens(string combined)
    {
        var tokens = combined.Split(' ', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
        if (tokens.Length <= 1) return combined;

        var result = new string?[tokens.Length];
        var seenGroups = new Dictionary<string, int>(tokens.Length, StringComparer.Ordinal);
        var activeCount = 0;

        for (var i = 0; i < tokens.Length; i++)
        {
            var token = tokens[i];
            var group = GetConflictGroup(token);
            if (group is not null)
            {
                if (seenGroups.TryGetValue(group, out var prevIndex))
                {
                    result[prevIndex] = null;
                    activeCount--;
                }
                seenGroups[group] = i;
            }

            result[i] = token;
            activeCount++;
        }

        if (activeCount == tokens.Length)
        {
            return string.Join(' ', tokens);
        }

        var filtered = new string[activeCount];
        var writeIdx = 0;
        for (var i = 0; i < result.Length; i++)
        {
            if (result[i] is not null)
            {
                filtered[writeIdx++] = result[i]!;
            }
        }

        return string.Join(' ', filtered);
    }

    private static string? GetConflictGroup(string token)
    {
        var colonIdx = token.LastIndexOf(':');
        var variantPrefix = colonIdx >= 0 ? token[..(colonIdx + 1)] : string.Empty;
        var utility = colonIdx >= 0 ? token[(colonIdx + 1)..] : token;

        if (utility.StartsWith("text-", StringComparison.Ordinal))
        {
            if (utility is "text-xs" or "text-sm" or "text-base" or "text-lg" or "text-xl" or "text-2xl" or "text-3xl")
                return $"{variantPrefix}text-size";
            if (utility is "text-left" or "text-center" or "text-right" or "text-justify")
                return $"{variantPrefix}text-align";
            return $"{variantPrefix}text-color";
        }

        foreach (var prefix in ConflictPrefixes)
        {
            if (utility.StartsWith(prefix, StringComparison.Ordinal))
            {
                return $"{variantPrefix}{prefix}";
            }
        }

        return null;
    }
}
