using BrfOnline.Dtos;
using FluentValidation;

namespace BrfOnline.Validation;

public sealed class QuestionRatePriorityUpsertValidator : AbstractValidator<QuestionRatePriorityUpsertRequest>
{
    public QuestionRatePriorityUpsertValidator()
    {
        RuleFor(x => x.Question)
            .NotEmpty().WithMessage("Pertanyaan prioritas wajib diisi.")
            .MaximumLength(256).WithMessage("Pertanyaan prioritas maksimal 256 karakter.");

        RuleFor(x => x.PriorityPercentage)
            .InclusiveBetween(1, 100)
            .WithMessage("Persentase prioritas harus antara 1 sampai 100.");
    }
}

public sealed class RatePriorityUpsertValidator : AbstractValidator<RatePriorityUpsertRequest>
{
    public RatePriorityUpsertValidator()
    {
        RuleFor(x => x.BrfId)
            .NotEqual(Guid.Empty).WithMessage("BRF wajib dipilih.");

        RuleFor(x => x.QuestionRatePriorityId)
            .NotEqual(Guid.Empty).WithMessage("Pertanyaan prioritas wajib dipilih.");

        RuleFor(x => x.Rate)
            .InclusiveBetween(0, 100)
            .WithMessage("Nilai rate harus antara 0 sampai 100.");
    }
}
