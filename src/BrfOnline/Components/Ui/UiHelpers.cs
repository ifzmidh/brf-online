using System.Text.RegularExpressions;

namespace BrfOnline.Components.Ui;

public static partial class UiHelpers
{
    private static readonly string[] ConflictPrefixes =
    [
        "bg-", "text-", "border-", "rounded-", "p-", "px-", "py-", "pt-", "pb-", "pl-", "pr-",
        "m-", "mx-", "my-", "mt-", "mb-", "ml-", "mr-", "w-", "h-", "min-w-", "min-h-", "max-w-",
        "gap-", "space-x-", "space-y-", "font-", "shadow-", "ring-"
    ];

    /// <summary>
    /// Menggabungkan daftar class CSS dan mengutamakan class terakhir jika ada utilitas yang bentrok.
    /// </summary>
    public static string Cn(params string?[] classes)
    {
        var tokens = new List<string>();
        foreach (var cls in classes)
        {
            if (string.IsNullOrWhiteSpace(cls)) continue;
            foreach (var token in cls.Split(' ', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries))
            {
                tokens.Add(token);
            }
        }

        var result = new List<string>();
        var seenGroups = new Dictionary<string, int>(StringComparer.Ordinal);

        foreach (var token in tokens)
        {
            var group = GetConflictGroup(token);
            if (group is not null && seenGroups.TryGetValue(group, out var prevIndex))
            {
                result[prevIndex] = string.Empty;
            }

            if (group is not null)
            {
                seenGroups[group] = result.Count;
            }

            result.Add(token);
        }

        return string.Join(' ', result.Where(t => !string.IsNullOrEmpty(t)));
    }

    private static string? GetConflictGroup(string token)
    {
        // Pertahankan varian pseudo/responsive terpisah (mis. hover:bg-..., md:px-...)
        var colonIdx = token.LastIndexOf(':');
        var variantPrefix = colonIdx >= 0 ? token[..(colonIdx + 1)] : string.Empty;
        var utility = colonIdx >= 0 ? token[(colonIdx + 1)..] : token;

        // Bedakan text-color vs text-size agar tidak saling menimpa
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
