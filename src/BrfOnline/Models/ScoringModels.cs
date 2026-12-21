namespace BrfOnline.Models;

public class ScoreCriterion
{
    public Guid Id { get; set; }
    public string Code { get; set; } = string.Empty;
    public string Name { get; set; } = string.Empty;
    public string? Description { get; set; }
    public decimal Weight { get; set; }
    public int SortOrder { get; set; }
    public bool IsActive { get; set; } = true;
    public List<ScoreLevel> Levels { get; set; } = [];
}

public class ScoreLevel
{
    public int Value { get; set; }
    public string Label { get; set; } = string.Empty;
    public string? Description { get; set; }
}

public class ScoreEntry
{
    public Guid CriterionId { get; set; }
    public string CriterionName { get; set; } = string.Empty;
    public decimal Weight { get; set; }
    public int MaxValue { get; set; }
    public int Value { get; set; }
    public string? Note { get; set; }
}

public class BrfScore
{
    public Guid BrfId { get; set; }
    public List<ScoreEntry> Entries { get; set; } = [];
    public decimal TotalScore { get; set; }
    public string? Note { get; set; }
    public string ScoredBy { get; set; } = string.Empty;
    public DateTime ScoredAt { get; set; }
}

public class RankingItem
{
    public int Rank { get; set; }
    public Guid BrfId { get; set; }
    public string? DocumentNumber { get; set; }
    public string Title { get; set; } = string.Empty;
    public string Department { get; set; } = string.Empty;
    public string RequestType { get; set; } = string.Empty;
    public decimal TotalScore { get; set; }
    public int? TargetQuarter { get; set; }
    public int? TargetYear { get; set; }
    public string? Category { get; set; }
}
