using BrfOnline.Entities;

namespace BrfOnline.Dtos;

public class BrfListQuery
{
    public string? Search { get; set; }
    public BrfStatus? Status { get; set; }
    public string? DepartmentId { get; set; }
    public string? RequestType { get; set; }
    public int? Year { get; set; }
    public int Page { get; set; } = 1;
    public int PageSize { get; set; } = 10;
    public string SortBy { get; set; } = "updatedAt";
    public string SortDir { get; set; } = "desc";
}

public class PagedResult<T>
{
    public List<T> Items { get; set; } = [];
    public int TotalCount { get; set; }
    public int Page { get; set; }
    public int PageSize { get; set; }
    public int TotalPages => PageSize <= 0 ? 1 : Math.Max(1, (int)Math.Ceiling((double)TotalCount / PageSize));
}

public class RankingQuery
{
    public int? Year { get; set; }
    public int? Quarter { get; set; }
    public string? DepartmentId { get; set; }
    public string? RequestType { get; set; }
}

public sealed class BrfDashboardSummaryItem
{
    public Guid Id { get; set; }
    public string Title { get; set; } = string.Empty;
    public string Department { get; set; } = string.Empty;
    public DateOnly FillDate { get; set; }
    public BrfStatus Status { get; set; }
}

public sealed class BrfDashboardSummary
{
    public int TotalCount { get; set; }
    public int DraftCount { get; set; }
    public int FinalCount { get; set; }
    public int ReviewedCount { get; set; }
    public int ScoredCount { get; set; }
    public int AverageScore { get; set; }
    public string? LatestTitle { get; set; }
    public DateTime? LatestUpdatedAt { get; set; }
    public List<BrfDashboardSummaryItem> TopBrfs { get; set; } = [];
}

public sealed record PdfFileResult(byte[] Bytes, string FileName);

public class ProblemDetailsError
{
    public string? Title { get; set; }
    public int? Status { get; set; }
    public string? Detail { get; set; }
    public Dictionary<string, string[]>? Errors { get; set; }
}

public class ApiResult<T>
{
    public bool IsSuccess { get; private set; }
    public int StatusCode { get; private set; }
    public T? Data { get; private set; }
    public string? ErrorMessage { get; private set; }
    public Dictionary<string, string[]> ValidationErrors { get; private set; } = new(StringComparer.OrdinalIgnoreCase);

    public static ApiResult<T> Success(T data, int statusCode = 200) => new()
    {
        IsSuccess = true,
        StatusCode = statusCode,
        Data = data
    };

    public static ApiResult<T> Failure(
        int statusCode,
        string errorMessage,
        Dictionary<string, string[]>? validationErrors = null) => new()
    {
        IsSuccess = false,
        StatusCode = statusCode,
        ErrorMessage = errorMessage,
        ValidationErrors = validationErrors is not null
            ? new Dictionary<string, string[]>(validationErrors, StringComparer.OrdinalIgnoreCase)
            : new Dictionary<string, string[]>(StringComparer.OrdinalIgnoreCase)
    };
}
