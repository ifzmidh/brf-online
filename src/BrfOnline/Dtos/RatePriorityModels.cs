namespace BrfOnline.Dtos;

public sealed class RatePriorityListQuery
{
    public Guid? BrfId { get; set; }
    public Guid? QuestionRatePriorityId { get; set; }
    public bool? IsActive { get; set; }
    public int Page { get; set; } = 1;
    public int PageSize { get; set; } = 10;
}

public sealed class QuestionRatePriorityDto
{
    public Guid Id { get; set; }
    public string Question { get; set; } = string.Empty;
    public int PriorityPercentage { get; set; }
    public bool IsActive { get; set; }
    public DateTime CreatedAt { get; set; }
    public DateTime UpdatedAt { get; set; }
}

public sealed class QuestionRatePriorityUpsertRequest
{
    public string Question { get; set; } = string.Empty;
    public int PriorityPercentage { get; set; }
    public bool IsActive { get; set; } = true;
}

public sealed class RatePriorityDto
{
    public Guid Id { get; set; }
    public Guid BrfId { get; set; }
    public Guid QuestionRatePriorityId { get; set; }
    public string Question { get; set; } = string.Empty;
    public int PriorityPercentage { get; set; }
    public int Rate { get; set; }
    public bool IsActive { get; set; }
    public DateTime CreatedAt { get; set; }
    public DateTime UpdatedAt { get; set; }
}

public sealed class RatePriorityUpsertRequest
{
    public Guid BrfId { get; set; }
    public Guid QuestionRatePriorityId { get; set; }
    public int Rate { get; set; }
    public bool IsActive { get; set; } = true;
}
