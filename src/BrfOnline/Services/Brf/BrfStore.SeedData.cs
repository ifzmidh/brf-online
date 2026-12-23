using BrfOnline.Dtos;
using BrfOnline.Entities;
using BrfOnline.Services.Scoring;
using BrfModel = BrfOnline.Entities.Brf;

namespace BrfOnline.Services.Brf;

public sealed partial class BrfStore
{
    private static LookupData CreateFallbackLookups() => new()
    {
        RequestTypes = ["New Application", "Enhancement", "Integration", "Report/Dashboard", "Infrastructure", "Lainnya"],
        Departments = [new() { Id = "PROD", Name = "Operasi Produksi" }, new() { Id = "HSSE", Name = "HSSE" }],
        Facilitators = [new() { Id = "it-br-shu", Name = "IT Business Relation SHU" }, new() { Id = "pdsi", Name = "PDSI" }],
        OwnerLevels = ["Manager", "Senior Manager", "VP", "SVP", "Director"],
        BusinessProcesses = [new() { Id = "RASCI-01", Name = "01. Eksplorasi & Manajemen Cadangan" }],
        SystemScopes = ["Subholding Upstream", "Regional / Zona", "Fungsi / Departemen Tunggal"],
        UsageFrequencies = ["Daily", "Weekly", "Monthly", "Yearly"],
        UserCountRanges = ["<10", "10-50", "51-100", "101-500", "501-1.000", ">1.000"],
        ConclusionCategories = ["New Application", "Enhancement", "Integration"]
    };

    private List<BrfModel> SeedBrfs() => CreateSampleBrfs();

    internal static List<BrfModel> CreateSampleBrfs()
    {
        var year = DateTime.Today.Year;
        return
        [
            new BrfModel
            {
                Id = Guid.Parse("11111111-1111-1111-1111-111111111101"),
                DocumentNumber = $"BRF/{year}/0001",
                Status = BrfStatus.Scored,
                RequestType = "New Application",
                Title = "Digitalisasi Pelaporan Operasi Sumur Harian",
                Department = "PROD",
                Facilitator = "IT Business Relation SHU",
                FillDate = DateOnly.FromDateTime(DateTime.Today.AddDays(-20)),
                FilledBy = "Andi Wijaya",
                UpdatedAt = DateTime.UtcNow.AddDays(-2),
                TotalScore = 84.5m,
                Description = new BrfDescription
                {
                    BusinessNeed = "Menggantikan pelaporan harian sumur berbasis spreadsheet manual menjadi aplikasi terpusat.",
                    BusinessValue = "Mempercepat konsolidasi data produksi harian hingga 70% dan mengurangi kesalahan input.",
                    PainPointAndOpportunity = "Data tersebar di banyak file Excel regional sehingga rekonsiliasi memakan waktu 3 hari.",
                    ImpactIfNotFulfilled = "Keterlambatan pelaporan produksi ke manajemen dan potensi ketidaksesuaian angka.",
                    Owner = new DocumentOwner { Name = "Teguh Prasetyo", Level = "Senior Manager" },
                    Pic = new PersonInCharge { Name = "Andi Wijaya", Email = "andi.wijaya@pertamina-placeholder.com", Phone = "081234567890" },
                    ProposedTarget = "Aplikasi web responsif dengan validasi otomatis dan integrasi dashboard produksi.",
                    BusinessProcessIds = ["RASCI-03", "RASCI-04"],
                    AlignedWithRkWpb = new AlignedWithRkWpb { Answer = true, Remark = "Masuk dalam inisiatif digitalisasi operasi WP&B tahun berjalan." },
                    SystemScope = "Subholding Upstream",
                    UsageFrequency = "Daily"
                },
                SupportingData =
                [
                    new() { Key = "sd_sop", Answer = true, Remark = "TKO Pelaporan Produksi No. 12/2025" },
                    new() { Key = "sd_data_source", Answer = true, Remark = "Database SCADA & Well Master" },
                    new() { Key = "sd_mockup", Answer = false }
                ],
                BusinessAnalysis =
                [
                    new() { Key = "ba_existing_app", Answer = false },
                    new() { Key = "ba_regulatory", Answer = true, Remark = "Pelaporan SKK Migas" },
                    new() { Key = "ba_kpi", Answer = true, Remark = "Waktu tutup buku harian < 2 jam" }
                ],
                CrossFunction = new CrossFunction
                {
                    Items =
                    [
                        new() { Key = "cf_integration", Answer = true, Remark = "Integrasi ke Data Warehouse Korporat" },
                        new() { Key = "cf_shared_data", Answer = true, Remark = "Digunakan oleh tim Reservoir & Keuangan" },
                        new() { Key = "cf_change_mgmt", Answer = true, Remark = "Sosialisasi ke operator lapangan" }
                    ],
                    UserCountRange = "101-500"
                },
                Estimation = new Estimation { TargetQuarter = 3, TargetYear = year, AvailableBudget = 850000000m },
                Conclusion = new Conclusion
                {
                    Category = "New Application",
                    CategoryNote = "Prioritas tinggi untuk operasional harian.",
                    Recommendation = "Direkomendasikan masuk backlog pengembangan Q2-Q3."
                },
                History =
                [
                    new() { Timestamp = DateTime.UtcNow.AddDays(-20), Actor = "Andi Wijaya", Action = "Draft dibuat" },
                    new() { Timestamp = DateTime.UtcNow.AddDays(-18), Actor = "Andi Wijaya", Action = $"Difinalisasi (BRF/{year}/0001)" },
                    new() { Timestamp = DateTime.UtcNow.AddDays(-10), Actor = "Rina Kusuma", Action = "Kesimpulan & Rekomendasi disimpan" },
                    new() { Timestamp = DateTime.UtcNow.AddDays(-2), Actor = "Rina Kusuma", Action = "Penilaian disimpan (Skor: 84.5)" }
                ]
            },
            new BrfModel
            {
                Id = Guid.Parse("11111111-1111-1111-1111-111111111102"),
                DocumentNumber = $"BRF/{year}/0002",
                Status = BrfStatus.Reviewed,
                RequestType = "Enhancement",
                Title = "Penambahan Modul Inspeksi K3L Mobile Offline",
                Department = "HSSE",
                Facilitator = "PDSI",
                FillDate = DateOnly.FromDateTime(DateTime.Today.AddDays(-12)),
                FilledBy = "Siti Rahmawati",
                UpdatedAt = DateTime.UtcNow.AddDays(-5),
                Description = new BrfDescription
                {
                    BusinessNeed = "Petugas lapangan memerlukan input temuan inspeksi K3L di area blank spot.",
                    BusinessValue = "Menurunkan temuan tidak tercatat dan mempercepat tindak lanjut hazard.",
                    PainPointAndOpportunity = "Saat ini input harus menunggu kembali ke camp dengan koneksi internet.",
                    ImpactIfNotFulfilled = "Risiko keterlambatan mitigasi temuan keselamatan kerja.",
                    Owner = new DocumentOwner { Name = "Rahmat Hidayat", Level = "VP" },
                    Pic = new PersonInCharge { Name = "Siti Rahmawati", Email = "siti.rahmawati@pertamina-placeholder.com", Phone = "081298765432" },
                    ProposedTarget = "Fitur sinkronisasi offline-first pada aplikasi HSSE eksisting.",
                    BusinessProcessIds = ["RASCI-05"],
                    AlignedWithRkWpb = new AlignedWithRkWpb { Answer = true, Remark = "Program Zero Accident HSSE." },
                    SystemScope = "Regional / Zona",
                    UsageFrequency = "Daily"
                },
                CrossFunction = new CrossFunction { UserCountRange = "501-1.000" },
                Estimation = new Estimation { TargetQuarter = 2, TargetYear = year, AvailableBudget = 420000000m },
                Conclusion = new Conclusion
                {
                    Category = "Enhancement",
                    CategoryNote = "Penambahan modul pada aplikasi HSSE eksisting.",
                    Recommendation = "Layak dilanjutkan ke tahap penilaian prioritas."
                },
                History =
                [
                    new() { Timestamp = DateTime.UtcNow.AddDays(-12), Actor = "Siti Rahmawati", Action = "Draft dibuat" },
                    new() { Timestamp = DateTime.UtcNow.AddDays(-11), Actor = "Siti Rahmawati", Action = $"Difinalisasi (BRF/{year}/0002)" },
                    new() { Timestamp = DateTime.UtcNow.AddDays(-5), Actor = "Budi Santoso", Action = "Kesimpulan & Rekomendasi disimpan" }
                ]
            },
            new BrfModel
            {
                Id = Guid.Parse("11111111-1111-1111-1111-111111111103"),
                DocumentNumber = $"BRF/{year}/0003",
                Status = BrfStatus.Final,
                RequestType = "Integration",
                Title = "Integrasi Data Kontrak Pengadaan ke Dashboard Vendor",
                Department = "PROD",
                Facilitator = "IT Business Relation SHU",
                FillDate = DateOnly.FromDateTime(DateTime.Today.AddDays(-6)),
                FilledBy = "Andi Wijaya",
                UpdatedAt = DateTime.UtcNow.AddDays(-6),
                Description = new BrfDescription
                {
                    BusinessNeed = "Menyatukan status realisasi kontrak dengan monitoring kinerja vendor.",
                    BusinessValue = "Transparansi serapan anggaran dan peringatan dini masa berlaku kontrak.",
                    PainPointAndOpportunity = "Rekap kontrak dilakukan manual tiap akhir bulan.",
                    ImpactIfNotFulfilled = "Potensi kontrak kedaluwarsa tanpa perpanjangan tepat waktu.",
                    Owner = new DocumentOwner { Name = "Teguh Prasetyo", Level = "Senior Manager" },
                    Pic = new PersonInCharge { Name = "Andi Wijaya", Email = "andi.wijaya@pertamina-placeholder.com", Phone = "081234567890" },
                    ProposedTarget = "API bridge terjadwal antara sistem ERP dan dashboard internal.",
                    BusinessProcessIds = ["RASCI-06", "RASCI-07"],
                    AlignedWithRkWpb = new AlignedWithRkWpb { Answer = false, Remark = "Usulan efisiensi lintas fungsi." },
                    SystemScope = "Subholding Upstream",
                    UsageFrequency = "Weekly"
                },
                CrossFunction = new CrossFunction { UserCountRange = "51-100" },
                Estimation = new Estimation { TargetQuarter = 4, TargetYear = year, AvailableBudget = 300000000m },
                History =
                [
                    new() { Timestamp = DateTime.UtcNow.AddDays(-6), Actor = "Andi Wijaya", Action = $"Difinalisasi (BRF/{year}/0003)" }
                ]
            },
            new BrfModel
            {
                Id = Guid.Parse("11111111-1111-1111-1111-111111111104"),
                DocumentNumber = null,
                Status = BrfStatus.Draft,
                RequestType = "Report/Dashboard",
                Title = "Dashboard Analitik Biaya Pengeboran per Wilayah",
                Department = "EXPL",
                Facilitator = "PDSI",
                FillDate = DateOnly.FromDateTime(DateTime.Today.AddDays(-1)),
                FilledBy = "Bambang Nugroho",
                UpdatedAt = DateTime.UtcNow.AddDays(-1),
                Description = new BrfDescription
                {
                    BusinessNeed = "Visualisasi perbandingan rencana vs realisasi biaya pengeboran.",
                    Owner = new DocumentOwner { Level = "Manager" }
                },
                CrossFunction = new CrossFunction { UserCountRange = "10-50" },
                Estimation = new Estimation { TargetQuarter = 1, TargetYear = year + 1, AvailableBudget = 250000000m },
                History =
                [
                    new() { Timestamp = DateTime.UtcNow.AddDays(-1), Actor = "Bambang Nugroho", Action = "Draft dibuat" }
                ]
            },
            new BrfModel
            {
                Id = Guid.Parse("11111111-1111-1111-1111-111111111105"),
                DocumentNumber = null,
                Status = BrfStatus.Draft,
                RequestType = "Enhancement",
                Title = "Otomasi Notifikasi Kalibrasi Alat Ukur Lapangan",
                Department = "PROD",
                Facilitator = "IT Business Relation SHU",
                FillDate = DateOnly.FromDateTime(DateTime.Today),
                FilledBy = "Andi Wijaya",
                UpdatedAt = DateTime.UtcNow,
                Description = new BrfDescription
                {
                    BusinessNeed = "Pengingat otomatis H-30 sebelum masa kalibrasi alat ukur berakhir."
                },
                Estimation = new Estimation { TargetQuarter = 4, TargetYear = year, AvailableBudget = 125000000m },
                History =
                [
                    new() { Timestamp = DateTime.UtcNow, Actor = "Andi Wijaya", Action = "Draft dibuat" }
                ]
            }
        ];
    }

    private static List<ScoreCriterion> SeedCriteria()
    {
        // PLACEHOLDER: 5 kriteria contoh berskala 1-5 dengan total bobot 100%
        List<ScoreLevel> defaultLevels =
        [
            new() { Value = 1, Label = "1 - Sangat Rendah", Description = "Dampak/urgensi minimal (PLACEHOLDER)" },
            new() { Value = 2, Label = "2 - Rendah", Description = "Dampak terbatas pada unit kecil (PLACEHOLDER)" },
            new() { Value = 3, Label = "3 - Sedang", Description = "Dampak cukup signifikan di tingkat fungsi (PLACEHOLDER)" },
            new() { Value = 4, Label = "4 - Tinggi", Description = "Dampak besar lintas fungsi/regional (PLACEHOLDER)" },
            new() { Value = 5, Label = "5 - Sangat Tinggi", Description = "Dampak strategis di tingkat Subholding (PLACEHOLDER)" }
        ];

        return
        [
            new() { Id = Guid.Parse("22222222-2222-2222-2222-222222222201"), Code = "BV", Name = "Business Value (PLACEHOLDER)", Description = "Nilai tambah dan efisiensi bisnis yang dihasilkan", Weight = 30, SortOrder = 1, IsActive = true, Levels = defaultLevels },
            new() { Id = Guid.Parse("22222222-2222-2222-2222-222222222202"), Code = "URG", Name = "Urgensi (PLACEHOLDER)", Description = "Tingkat kedaruratan operasional atau kepatuhan", Weight = 25, SortOrder = 2, IsActive = true, Levels = defaultLevels },
            new() { Id = Guid.Parse("22222222-2222-2222-2222-222222222203"), Code = "ALIGN", Name = "Alignment RK/WP&B (PLACEHOLDER)", Description = "Keselarasan dengan Rencana Kerja dan WP&B", Weight = 20, SortOrder = 3, IsActive = true, Levels = defaultLevels },
            new() { Id = Guid.Parse("22222222-2222-2222-2222-222222222204"), Code = "USR", Name = "Jumlah Pengguna (PLACEHOLDER)", Description = "Cakupan jumlah pengguna terdampak", Weight = 15, SortOrder = 4, IsActive = true, Levels = defaultLevels },
            new() { Id = Guid.Parse("22222222-2222-2222-2222-222222222205"), Code = "COST", Name = "Kelayakan Dana/Biaya (PLACEHOLDER)", Description = "Kewajaran estimasi dana terhadap manfaat", Weight = 10, SortOrder = 5, IsActive = true, Levels = defaultLevels }
        ];
    }

    private void SeedScores()
    {
        var scoredBrfId = Guid.Parse("11111111-1111-1111-1111-111111111101");
        _scores[scoredBrfId] = new BrfScore
        {
            BrfId = scoredBrfId,
            ScoredBy = "Rina Kusuma",
            ScoredAt = DateTime.UtcNow.AddDays(-2),
            TotalScore = 84.5m,
            Note = "Kebutuhan operasional kritis dengan dukungan data yang lengkap.",
            Entries =
            [
                new() { CriterionId = _criteria[0].Id, CriterionName = _criteria[0].Name, Weight = 30, MaxValue = 5, Value = 5, Note = "Efisiensi harian tinggi" },
                new() { CriterionId = _criteria[1].Id, CriterionName = _criteria[1].Name, Weight = 25, MaxValue = 5, Value = 4 },
                new() { CriterionId = _criteria[2].Id, CriterionName = _criteria[2].Name, Weight = 20, MaxValue = 5, Value = 4 },
                new() { CriterionId = _criteria[3].Id, CriterionName = _criteria[3].Name, Weight = 15, MaxValue = 5, Value = 4 },
                new() { CriterionId = _criteria[4].Id, CriterionName = _criteria[4].Name, Weight = 10, MaxValue = 5, Value = 4 }
            ]
        };
    }
}
