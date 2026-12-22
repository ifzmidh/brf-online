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

    public static readonly string[] All =
    [
        BrfCreate, BrfReadOwn, BrfReadAll, BrfEditOwn, BrfDeleteOwn,
        BrfFinalize, ConclusionWrite, ScoreWrite, RankingRead, CriteriaManage, PdfExport, MasterDataAccess
    ];
}
