namespace BrfOnline.Dtos;

public static class AnnouncementCategories
{
    public static readonly string[] All = ["Info", "Penting", "Jadwal", "Pemeliharaan"];
}

public sealed class AnnouncementQuery
{
    public string? Search { get; set; }
    public string? Category { get; set; }
    public bool? IsPublished { get; set; }
    public bool? IsPinned { get; set; }
    public bool OnlyActive { get; set; }
    public int Page { get; set; } = 1;
    public int PageSize { get; set; } = 10;
}

public sealed class AnnouncementDto
{
    public Guid Id { get; set; }
    public string Title { get; set; } = string.Empty;
    public string ContentMarkdown { get; set; } = string.Empty;
    public string Category { get; set; } = "Info";
    public bool IsPinned { get; set; }
    public bool IsPublished { get; set; }
    public DateTime? PublishedAt { get; set; }
    public DateTime? ExpiresAt { get; set; }
    public string CreatedBy { get; set; } = string.Empty;
    public DateTime CreatedAt { get; set; }
    public DateTime UpdatedAt { get; set; }
}

public sealed class AnnouncementUpsertRequest
{
    public string Title { get; set; } = string.Empty;
    public string ContentMarkdown { get; set; } = string.Empty;
    public string Category { get; set; } = "Info";
    public bool IsPinned { get; set; }
    public bool IsPublished { get; set; } = true;
    public DateTime? ExpiresAt { get; set; }
}
