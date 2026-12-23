using BrfOnline.Entities;
using FluentValidation;

namespace BrfOnline.Validation;

public sealed class BrfFinalValidator : AbstractValidator<Brf>
{
    public static readonly HashSet<string> AllowedOwnerLevels = new(StringComparer.OrdinalIgnoreCase)
    {
        "Manager",
        "Senior Manager",
        "VP",
        "SVP",
        "Director"
    };

    public BrfFinalValidator()
    {
        // Langkah 1: Informasi Umum
        RuleFor(x => x.RequestType)
            .NotEmpty().WithMessage("Jenis kebutuhan wajib dipilih.");
        RuleFor(x => x.Title)
            .NotEmpty().WithMessage("Usulan kebutuhan wajib diisi.")
            .MaximumLength(200).WithMessage("Usulan kebutuhan maksimal 200 karakter.");
        RuleFor(x => x.Department)
            .NotEmpty().WithMessage("Fungsi/Departemen user wajib dipilih.");
        RuleFor(x => x.Facilitator)
            .NotEmpty().WithMessage("Fasilitator Business Solution wajib dipilih.");
        RuleFor(x => x.FillDate)
            .NotEqual(default(DateOnly)).WithMessage("Tanggal pengisian wajib diisi.");

        // Langkah 2: Deskripsi Singkat Kebutuhan
        RuleFor(x => x.Description.BusinessNeed)
            .NotEmpty().WithMessage("Latar belakang permintaan (Business Need) wajib diisi.");
        RuleFor(x => x.Description.BusinessValue)
            .NotEmpty().WithMessage("Business Value wajib diisi.");
        RuleFor(x => x.Description.PainPointAndOpportunity)
            .NotEmpty().WithMessage("Permasalahan (Pain Point) dan Peluang Bisnis wajib diisi.");
        RuleFor(x => x.Description.ImpactIfNotFulfilled)
            .NotEmpty().WithMessage("Dampak apabila permintaan tidak terpenuhi wajib diisi.");

        RuleFor(x => x.Description.Owner.Name)
            .NotEmpty().WithMessage("Nama Penanggung Jawab wajib diisi.");
        RuleFor(x => x.Description.Owner.Level)
            .NotEmpty().WithMessage("Level jabatan Penanggung Jawab wajib dipilih.")
            .Must(level => AllowedOwnerLevels.Contains(level))
            .WithMessage("Level Penanggung Jawab minimal Manager (Manager, Senior Manager, VP, SVP, atau Director).");

        RuleFor(x => x.Description.Pic.Name)
            .NotEmpty().WithMessage("Nama PIC wajib diisi.");
        RuleFor(x => x.Description.Pic.Email)
            .NotEmpty().WithMessage("Email PIC wajib diisi.")
            .EmailAddress().WithMessage("Format email PIC tidak valid.");
        RuleFor(x => x.Description.Pic.Phone)
            .NotEmpty().WithMessage("Nomor telepon PIC wajib diisi.");

        RuleFor(x => x.Description.ProposedTarget)
            .NotEmpty().WithMessage("Target solusi yang diusulkan wajib diisi.");
        RuleFor(x => x.Description.BusinessProcessIds)
            .NotEmpty().WithMessage("Pilih minimal satu proses bisnis (RASCI) yang didukung.");

        RuleFor(x => x.Description.AlignedWithRkWpb.Answer)
            .NotNull().WithMessage("Pilih Ya atau Tidak untuk keselarasan dengan RK & WP&B.");
        RuleFor(x => x.Description.AlignedWithRkWpb.Remark)
            .NotEmpty()
            .WithMessage("Keterangan keselarasan RK & WP&B wajib diisi (isi '-' jika tidak ada).");

        RuleFor(x => x.Description.SystemScope)
            .NotEmpty().WithMessage("Scope sistem wajib dipilih.");
        RuleFor(x => x.Description.UsageFrequency)
            .NotEmpty().WithMessage("Frekuensi penggunaan sistem wajib dipilih.");

        // Langkah 3: Data Pendukung
        RuleForEach(x => x.SupportingData).SetValidator(new YesNoItemValidator("Data Pendukung"));

        // Langkah 4: Analisa Kebutuhan Bisnis
        RuleForEach(x => x.BusinessAnalysis).SetValidator(new YesNoItemValidator("Analisa Kebutuhan Bisnis"));

        // Langkah 5: Keterkaitan Antarfungsi
        RuleForEach(x => x.CrossFunction.Items).SetValidator(new YesNoItemValidator("Keterkaitan Antarfungsi"));
        RuleFor(x => x.CrossFunction.UserCountRange)
            .NotEmpty().WithMessage("Jumlah pengguna solusi wajib dipilih.");

        // Langkah 6: Estimasi Pelaksanaan & Komentar
        RuleFor(x => x.Estimation.TargetQuarter)
            .NotNull().WithMessage("Quarter target wajib dipilih.")
            .InclusiveBetween(1, 4).WithMessage("Quarter target harus Q1-Q4.");
        RuleFor(x => x.Estimation.TargetYear)
            .NotNull().WithMessage("Tahun target wajib dipilih.")
            .Must(year =>
            {
                if (!year.HasValue) return false;
                var minYear = DateTime.Today.Year;
                return year.Value >= minYear && year.Value <= minYear + 5;
            })
            .WithMessage(_ =>
            {
                var minYear = DateTime.Today.Year;
                return $"Tahun target harus antara {minYear} dan {minYear + 5}.";
            });
        RuleFor(x => x.Estimation.AvailableBudget)
            .NotNull().WithMessage("Dana yang dapat digunakan wajib diisi.")
            .GreaterThanOrEqualTo(0).WithMessage("Dana yang dapat digunakan tidak boleh negatif.");
    }
}

internal sealed class YesNoItemValidator : AbstractValidator<YesNoItem>
{
    public YesNoItemValidator(string sectionName)
    {
        RuleFor(x => x.Answer)
            .NotNull().WithMessage($"Pertanyaan pada bagian {sectionName} wajib dijawab (Ya/Tidak).");
        RuleFor(x => x.Remark)
            .NotEmpty()
            .WithMessage($"Keterangan pada {sectionName} wajib diisi (isi '-' jika tidak ada).");
    }
}
