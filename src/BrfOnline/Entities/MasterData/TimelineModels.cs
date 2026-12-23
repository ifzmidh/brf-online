namespace BrfOnline.Entities;

public class Timeline
{
  public Guid Id { get; set; } = Guid.NewGuid();
  public required string Question { get; set; }
  public required int Sequence { get; set; }
  public required DateOnly StartDate { get; set; }
  public DateOnly EndDate { get; set; }
  public bool IsActive { get; set; } = true;
  public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
  public DateTime UpdatedAt { get; set; } = DateTime.UtcNow;
}