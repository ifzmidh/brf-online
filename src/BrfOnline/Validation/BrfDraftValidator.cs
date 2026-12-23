using BrfOnline.Entities;
using FluentValidation;

namespace BrfOnline.Validation;

public sealed class BrfDraftValidator : AbstractValidator<Brf>
{
    public BrfDraftValidator()
    {
        RuleFor(x => x.Title)
            .NotEmpty().WithMessage("Usulan kebutuhan wajib diisi untuk menyimpan draft.")
            .MaximumLength(200).WithMessage("Usulan kebutuhan maksimal 200 karakter.");

        RuleFor(x => x.Estimation.AvailableBudget)
            .GreaterThanOrEqualTo(0).When(x => x.Estimation.AvailableBudget.HasValue)
            .WithMessage("Dana yang dapat digunakan tidak boleh negatif.");
    }
}
