using System.Text.Json.Serialization;

namespace BrfOnline.Models;

[JsonConverter(typeof(JsonStringEnumConverter))]
public enum BrfStatus
{
    Draft,
    Final,
    Reviewed,
    Scored
}

public class YesNoItem
{
    public string Key { get; set; } = string.Empty;
    public bool? Answer { get; set; }
    public string? Remark { get; set; }
}

public class DocumentOwner
{
    public string Name { get; set; } = string.Empty;
    public string Level { get; set; } = string.Empty;
}

public class PersonInCharge
{
    public string Name { get; set; } = string.Empty;
    public string Email { get; set; } = string.Empty;
    public string Phone { get; set; } = string.Empty;
}

public class AlignedWithRkWpb
{
    public bool? Answer { get; set; }
    public string? Remark { get; set; }
}

public class BrfDescription
{
    public string BusinessNeed { get; set; } = string.Empty;
    public string BusinessValue { get; set; } = string.Empty;
    public string PainPointAndOpportunity { get; set; } = string.Empty;
    public string ImpactIfNotFulfilled { get; set; } = string.Empty;
    public DocumentOwner Owner { get; set; } = new();
    public PersonInCharge Pic { get; set; } = new();
    public string ProposedTarget { get; set; } = string.Empty;
    public List<string> BusinessProcessIds { get; set; } = [];
    public AlignedWithRkWpb AlignedWithRkWpb { get; set; } = new();
    public string SystemScope { get; set; } = string.Empty;
    public string UsageFrequency { get; set; } = string.Empty;
}

public class CrossFunction
{
    public List<YesNoItem> Items { get; set; } = [];
    public string UserCountRange { get; set; } = string.Empty;
}

public class Estimation
{
    public int? TargetQuarter { get; set; }
    public int? TargetYear { get; set; }
    public decimal? AvailableBudget { get; set; }
}

public class Conclusion
{
    public string? Category { get; set; }
    public string? CategoryNote { get; set; }
    public string? Recommendation { get; set; }
}

public class BrfHistoryItem
{
    public DateTime Timestamp { get; set; }
    public string Actor { get; set; } = string.Empty;
    public string Action { get; set; } = string.Empty;
    public string? Note { get; set; }
}

public class Brf
{
    public Guid Id { get; set; }
    public string? DocumentNumber { get; set; }
    public BrfStatus Status { get; set; } = BrfStatus.Draft;
    public string RequestType { get; set; } = string.Empty;
    public string Title { get; set; } = string.Empty;
    public string Department { get; set; } = string.Empty;
    public string? Facilitator { get; set; }
    public DateOnly FillDate { get; set; } = DateOnly.FromDateTime(DateTime.Today);
    public BrfDescription Description { get; set; } = new();
    public List<YesNoItem> SupportingData { get; set; } = [];
    public List<YesNoItem> BusinessAnalysis { get; set; } = [];
    public CrossFunction CrossFunction { get; set; } = new();
    public Estimation Estimation { get; set; } = new();
    public string? AdditionalComments { get; set; }
    public string FilledBy { get; set; } = string.Empty;
    public Conclusion Conclusion { get; set; } = new();
    public DateTime UpdatedAt { get; set; } = DateTime.UtcNow;

    // Ringkasan skor opsional untuk tampilan daftar/riwayat
    public decimal? TotalScore { get; set; }
    public List<BrfHistoryItem> History { get; set; } = [];
}
