using FluentValidation.Results;

namespace BrfOnline.Validation;

public static class ValidationHelpers
{
    public static Dictionary<string, string[]> ToErrorDictionary(ValidationResult result)
    {
        var dict = new Dictionary<string, string[]>(StringComparer.OrdinalIgnoreCase);
        foreach (var group in result.Errors.GroupBy(e => NormalizePath(e.PropertyName), StringComparer.OrdinalIgnoreCase))
        {
            dict[group.Key] = group.Select(e => e.ErrorMessage).Distinct().ToArray();
        }
        return dict;
    }

    public static string NormalizePath(string path)
    {
        if (string.IsNullOrWhiteSpace(path)) return string.Empty;
        // Ubah PascalCase ke camelCase per segmen agar seragam dengan error 422 dari API
        var segments = path.Split('.');
        for (var i = 0; i < segments.Length; i++)
        {
            var seg = segments[i];
            if (seg.Length > 0 && char.IsUpper(seg[0]))
            {
                segments[i] = char.ToLowerInvariant(seg[0]) + seg[1..];
            }
        }
        return string.Join('.', segments);
    }

    public static string? GetError(IReadOnlyDictionary<string, string[]> errors, string fieldPath)
        => errors.TryGetValue(fieldPath, out var msgs) && msgs.Length > 0 ? msgs[0] : null;

    public static int GetStepForPath(string path)
    {
        var p = path.ToLowerInvariant();
        if (p is "requesttype" or "title" or "department" or "facilitator" or "filldate")
            return 0;
        if (p.StartsWith("description.", StringComparison.Ordinal))
            return 1;
        if (p.StartsWith("supportingdata", StringComparison.Ordinal))
            return 2;
        if (p.StartsWith("businessanalysis", StringComparison.Ordinal))
            return 3;
        if (p.StartsWith("crossfunction", StringComparison.Ordinal))
            return 4;
        if (p.StartsWith("estimation", StringComparison.Ordinal) || p == "additionalcomments")
            return 5;
        return 6;
    }
}
