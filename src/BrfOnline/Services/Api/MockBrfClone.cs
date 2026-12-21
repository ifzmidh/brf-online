using BrfOnline.Models;

namespace BrfOnline.Services.Api;

internal static class MockBrfClone
{
    internal static Brf Clone(Brf src) => new()
    {
        Id = src.Id,
        DocumentNumber = src.DocumentNumber,
        Status = src.Status,
        RequestType = src.RequestType,
        Title = src.Title,
        Department = src.Department,
        Facilitator = src.Facilitator,
        FillDate = src.FillDate,
        Description = new BrfDescription
        {
            BusinessNeed = src.Description.BusinessNeed,
            BusinessValue = src.Description.BusinessValue,
            PainPointAndOpportunity = src.Description.PainPointAndOpportunity,
            ImpactIfNotFulfilled = src.Description.ImpactIfNotFulfilled,
            Owner = new DocumentOwner { Name = src.Description.Owner.Name, Level = src.Description.Owner.Level },
            Pic = new PersonInCharge { Name = src.Description.Pic.Name, Email = src.Description.Pic.Email, Phone = src.Description.Pic.Phone },
            ProposedTarget = src.Description.ProposedTarget,
            BusinessProcessIds = [..src.Description.BusinessProcessIds],
            AlignedWithRkWpb = new AlignedWithRkWpb { Answer = src.Description.AlignedWithRkWpb.Answer, Remark = src.Description.AlignedWithRkWpb.Remark },
            SystemScope = src.Description.SystemScope,
            UsageFrequency = src.Description.UsageFrequency
        },
        SupportingData = src.SupportingData.Select(i => new YesNoItem { Key = i.Key, Answer = i.Answer, Remark = i.Remark }).ToList(),
        BusinessAnalysis = src.BusinessAnalysis.Select(i => new YesNoItem { Key = i.Key, Answer = i.Answer, Remark = i.Remark }).ToList(),
        CrossFunction = new CrossFunction
        {
            Items = src.CrossFunction.Items.Select(i => new YesNoItem { Key = i.Key, Answer = i.Answer, Remark = i.Remark }).ToList(),
            UserCountRange = src.CrossFunction.UserCountRange
        },
        Estimation = new Estimation
        {
            TargetQuarter = src.Estimation.TargetQuarter,
            TargetYear = src.Estimation.TargetYear,
            AvailableBudget = src.Estimation.AvailableBudget
        },
        AdditionalComments = src.AdditionalComments,
        FilledBy = src.FilledBy,
        Conclusion = new Conclusion
        {
            Category = src.Conclusion.Category,
            CategoryNote = src.Conclusion.CategoryNote,
            Recommendation = src.Conclusion.Recommendation
        },
        UpdatedAt = src.UpdatedAt,
        TotalScore = src.TotalScore,
        History = src.History.Select(h => new BrfHistoryItem { Timestamp = h.Timestamp, Actor = h.Actor, Action = h.Action, Note = h.Note }).ToList()
    };
}
