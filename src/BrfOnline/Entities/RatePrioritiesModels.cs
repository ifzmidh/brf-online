namespace BrfOnline.Entities;

public class RatePriorities
{
  public Guid Id { get; set; } = Guid.NewGuid();
  public int Rate { get; set; }
  public required Guid QuestionRatePriorityId { get; set; }
  public required Guid BrfId { get; set; }
  public QuestionRatePriorities? QuestionRatePriority { get; set; }
  public Brf? Brf { get; set; }
  public bool IsActive { get; set; } = true;
  public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
  public DateTime UpdatedAt { get; set; } = DateTime.UtcNow;
}