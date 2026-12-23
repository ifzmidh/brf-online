using BrfOnline.Dtos;
using FluentValidation;

namespace BrfOnline.Validation;

public sealed class AnnouncementUpsertValidator : AbstractValidator<AnnouncementUpsertRequest>
{
    public AnnouncementUpsertValidator()
    {
        RuleFor(x => x.Title)
            .NotEmpty().WithMessage("Judul pengumuman wajib diisi.")
            .MaximumLength(200).WithMessage("Judul pengumuman maksimal 200 karakter.");

        RuleFor(x => x.ContentMarkdown)
            .NotEmpty().WithMessage("Isi pengumuman wajib diisi.")
            .MaximumLength(10000).WithMessage("Isi pengumuman maksimal 10.000 karakter.");

        RuleFor(x => x.Category)
            .NotEmpty().WithMessage("Kategori pengumuman wajib dipilih.")
            .Must(c => AnnouncementCategories.All.Contains(c, StringComparer.OrdinalIgnoreCase))
            .WithMessage("Kategori pengumuman tidak valid.");
    }
}
