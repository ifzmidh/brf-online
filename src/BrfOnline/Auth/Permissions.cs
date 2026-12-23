namespace BrfOnline.Auth;

public static class Permissions
{
    public const string ClaimType = "permission";

    public const string BrfCreate = "brf.create";
    public const string BrfReadOwn = "brf.read.own";
    public const string BrfReadAll = "brf.read.all";
    public const string BrfEditOwn = "brf.edit.own";
    public const string BrfDeleteOwn = "brf.delete.own";
    public const string BrfFinalize = "brf.finalize";
    public const string ConclusionWrite = "conclusion.write";
    public const string ScoreWrite = "score.write";
    public const string RankingRead = "ranking.read";
    public const string CriteriaManage = "criteria.manage";
    public const string PdfExport = "pdf.export";
    public const string MasterDataAccess = "masterdata.access";
    public const string AnnouncementManage = "announcement.manage";

    public static readonly string[] All =
    [
        BrfCreate, BrfReadOwn, BrfReadAll, BrfEditOwn, BrfDeleteOwn,
        BrfFinalize, ConclusionWrite, ScoreWrite, RankingRead, CriteriaManage, PdfExport,
        MasterDataAccess, AnnouncementManage
    ];

    public static readonly string[] Pemohon =
    [
        BrfCreate,
        BrfReadOwn,
        BrfEditOwn,
        BrfDeleteOwn,
        BrfFinalize,
        PdfExport
    ];

    public static readonly string[] BusinessSolution =
    [
        BrfReadAll,
        ConclusionWrite,
        ScoreWrite,
        RankingRead,
        PdfExport,
        AnnouncementManage
    ];

    public static readonly string[] Admin =
    [
        ..BusinessSolution,
        CriteriaManage,
        MasterDataAccess
    ];

    public static string[] GetForRole(string? roleCodeOrName)
    {
        if (string.IsNullOrWhiteSpace(roleCodeOrName))
        {
            return [];
        }

        return roleCodeOrName.Trim().ToUpperInvariant() switch
        {
            "ADMIN" => Admin,
            "BSOL" or "BUSINESS SOLUTION" => BusinessSolution,
            "PEMOHON" or "USER" => Pemohon,
            _ => []
        };
    }
}
