using BrfOnline.Dtos;
using FluentValidation;

namespace BrfOnline.Validation;

public sealed class TimelineUpsertValidator : AbstractValidator<TimelineUpsertRequest>
{
    public TimelineUpsertValidator()
    {
        RuleFor(x => x.Question)
            .NotEmpty().WithMessage("Pertanyaan timeline wajib diisi.")
            .MaximumLength(200).WithMessage("Judul timeline maksimal 200 karakter.");

        RuleFor(x => x.Sequence)
            .GreaterThan(0).WithMessage("Urutan timeline harus lebih besar dari 0.");

        RuleFor(x => x.StartDate)
            .LessThanOrEqualTo(x => x.EndDate).WithMessage("Tanggal mulai harus lebih kecil atau sama dengan tanggal selesai.");

        RuleFor(x => x.EndDate)
            .GreaterThanOrEqualTo(x => x.StartDate).WithMessage("Tanggal selesai harus lebih besar atau sama dengan tanggal mulai.");

        RuleFor(x => x.IsActive)
            .NotNull().WithMessage("Status aktif timeline wajib diisi.");
    }
}
