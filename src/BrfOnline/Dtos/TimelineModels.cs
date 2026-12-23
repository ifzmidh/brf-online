namespace BrfOnline.Dtos;

public sealed record TimelineDto(
    Guid Id,
    string Question,
    int Sequence,
    DateOnly StartDate,
    DateOnly EndDate,
    bool IsActive,
    DateTime CreatedAt,
    DateTime UpdatedAt);

public sealed class TimelineUpsertRequest
{
    public string Question { get; set; } = string.Empty;
    public int Sequence { get; set; } = 1;
    public DateOnly StartDate { get; set; } = DateOnly.FromDateTime(DateTime.UtcNow);
    public DateOnly EndDate { get; set; } = DateOnly.FromDateTime(DateTime.UtcNow);
    public bool IsActive { get; set; } = true;
}
