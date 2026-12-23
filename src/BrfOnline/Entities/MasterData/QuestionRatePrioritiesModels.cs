namespace BrfOnline.Entities;

public class QuestionRatePriorities
{
  public Guid Id { get; set; } = Guid.NewGuid();
  public required string Question { get; set; }
  public required int PriorityPercentage { get; set; }
  public bool IsActive { get; set; } = true;
  public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
  public DateTime UpdatedAt { get; set; } = DateTime.UtcNow;
}