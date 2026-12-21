namespace BrfOnline.Models;

public class LookupItem
{
    public string Id { get; set; } = string.Empty;
    public string Name { get; set; } = string.Empty;
}

public class QuestionConfig
{
    public string Key { get; set; } = string.Empty;
    public string Label { get; set; } = string.Empty;
}

public class HrisEmployee
{
    public string Id { get; set; } = string.Empty;
    public string Nip { get; set; } = string.Empty;
    public string Name { get; set; } = string.Empty;
    public string PositionTitle { get; set; } = string.Empty;
    public string Level { get; set; } = string.Empty;
    public string Email { get; set; } = string.Empty;
    public string Phone { get; set; } = string.Empty;
    public string DepartmentId { get; set; } = string.Empty;
}

public class LookupData
{
    public List<string> RequestTypes { get; set; } = [];
    public List<LookupItem> Departments { get; set; } = [];
    public List<LookupItem> Facilitators { get; set; } = [];
    public List<string> OwnerLevels { get; set; } = [];
    public List<LookupItem> BusinessProcesses { get; set; } = [];
    public List<string> SystemScopes { get; set; } = [];
    public List<string> UsageFrequencies { get; set; } = [];
    public List<string> UserCountRanges { get; set; } = [];
    public List<QuestionConfig> SupportingDataQuestions { get; set; } = [];
    public List<QuestionConfig> BusinessAnalysisQuestions { get; set; } = [];
    public List<QuestionConfig> CrossFunctionQuestions { get; set; } = [];
    public List<string> ConclusionCategories { get; set; } = [];
    public List<HrisEmployee> HrisEmployees { get; set; } = [];
}
