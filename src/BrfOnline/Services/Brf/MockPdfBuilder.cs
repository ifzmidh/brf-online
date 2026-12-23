using System.Globalization;
using System.Text;
using BrfOnline.Dtos;
using BrfOnline.Entities;
using BrfModel = BrfOnline.Entities.Brf;

namespace BrfOnline.Services.Brf;

internal static class MockPdfBuilder
{
    private const int PageWidth = 595;
    private const int PageHeight = 842;
    private const int MarginX = 48;
    private const int TopY = 790;
    private const int BottomY = 54;
    private const int MaxCharsPerLine = 84;

    private sealed record PdfLine(string Text, bool Bold, int Size, int SpacingAfter);

    public static byte[] Build(BrfModel brf, LookupData? lookups = null, BrfScore? score = null)
    {
        var lines = new List<PdfLine>();

        void AddHeading(string text, int size = 12)
        {
            lines.Add(new PdfLine("", false, 10, 6));
            lines.Add(new PdfLine(text, true, size, 16));
        }

        void AddWrapped(string label, string? value)
        {
            var val = string.IsNullOrWhiteSpace(value) ? "-" : value.Replace('\r', ' ').Replace('\n', ' ').Trim();
            var full = string.IsNullOrEmpty(label) ? val : $"{label}: {val}";
            foreach (var chunk in WrapText(full, MaxCharsPerLine))
            {
                lines.Add(new PdfLine(chunk, false, 9, 13));
            }
        }

        void AddYesNoSection(string title, List<YesNoItem> items, List<QuestionConfig>? configs)
        {
            AddHeading(title);
            if (items.Count == 0 && (configs is null || configs.Count == 0))
            {
                AddWrapped("", "Belum ada isian.");
                return;
            }

            var configMap = configs is { Count: > 0 }
                ? configs.ToDictionary(static c => c.Key, static c => c.Label, StringComparer.Ordinal)
                : null;
            var itemMap = items.ToDictionary(static x => x.Key, StringComparer.Ordinal);

            var keys = configs is { Count: > 0 }
                ? configs.Select(static c => c.Key).Union(items.Select(static i => i.Key)).ToList()
                : items.Select(static i => i.Key).ToList();

            for (var i = 0; i < keys.Count; i++)
            {
                var key = keys[i];
                var qLabel = configMap is not null && configMap.TryGetValue(key, out var lbl) ? lbl : key;
                itemMap.TryGetValue(key, out var item);
                var ansText = item?.Answer switch
                {
                    true => "Ya",
                    false => "Tidak",
                    _ => "Belum dijawab"
                };

                AddWrapped($"{i + 1}. {qLabel}", $"[{ansText}]");
                AddWrapped("   Catatan", item?.Remark);
            }
        }

        // Header Dokumen
        lines.Add(new PdfLine("BUSINESS REQUIREMENT FORM (BRF)", true, 15, 20));
        lines.Add(new PdfLine($"No. Dokumen : {brf.DocumentNumber ?? "(Draft - Belum Diterbitkan)"}", true, 10, 14));
        lines.Add(new PdfLine($"Status      : {brf.Status}", true, 10, 14));
        lines.Add(new PdfLine(new string('-', 82), false, 9, 12));

        // 1. Informasi Umum
        AddHeading("1. INFORMASI UMUM");
        AddWrapped("Usulan Kebutuhan", brf.Title);
        AddWrapped("Jenis Kebutuhan", brf.RequestType);
        AddWrapped("Fungsi / Departemen", brf.Department);
        AddWrapped("Fasilitator", brf.Facilitator);
        AddWrapped("Tanggal Pengisian", brf.FillDate.ToString("dd MMMM yyyy", CultureInfo.InvariantCulture));
        AddWrapped("Nama Pengisi", brf.FilledBy);

        // 2. Deskripsi Singkat Kebutuhan
        AddHeading("2. DESKRIPSI SINGKAT KEBUTUHAN");
        AddWrapped("Latar Belakang (Business Need)", brf.Description.BusinessNeed);
        AddWrapped("Business Value", brf.Description.BusinessValue);
        AddWrapped("Pain Point & Peluang Bisnis", brf.Description.PainPointAndOpportunity);
        AddWrapped("Dampak Jika Tidak Terpenuhi", brf.Description.ImpactIfNotFulfilled);
        AddWrapped("Penanggung Jawab", $"{OrDash(brf.Description.Owner.Name)} ({OrDash(brf.Description.Owner.Level)})");
        AddWrapped("PIC", $"{OrDash(brf.Description.Pic.Name)} | {OrDash(brf.Description.Pic.Email)} | {OrDash(brf.Description.Pic.Phone)}");
        AddWrapped("Target Solusi yang Diusulkan", brf.Description.ProposedTarget);

        var processMap = lookups?.BusinessProcesses.ToDictionary(static p => p.Id, static p => p.Name, StringComparer.Ordinal);
        var procNames = brf.Description.BusinessProcessIds
            .Select(id => processMap is not null && processMap.TryGetValue(id, out var name) ? name : id)
            .ToList();
        AddWrapped("Mendukung Proses Bisnis (RASCI)", procNames.Count > 0 ? string.Join("; ", procNames) : "-");

        var rkAns = brf.Description.AlignedWithRkWpb.Answer switch
        {
            true => "Ya",
            false => "Tidak",
            _ => "Belum dijawab"
        };
        AddWrapped("Selaras dengan RK & WP&B", $"[{rkAns}] Catatan: {OrDash(brf.Description.AlignedWithRkWpb.Remark)}");
        AddWrapped("Scope Sistem", brf.Description.SystemScope);
        AddWrapped("Frekuensi Penggunaan", brf.Description.UsageFrequency);

        // 3. Data Pendukung
        AddYesNoSection("3. DATA PENDUKUNG", brf.SupportingData, lookups?.SupportingDataQuestions);

        // 4. Analisa Kebutuhan Bisnis
        AddYesNoSection("4. ANALISA KEBUTUHAN BISNIS", brf.BusinessAnalysis, lookups?.BusinessAnalysisQuestions);

        // 5. Keterkaitan Antarfungsi
        AddYesNoSection("5. KETERKAITAN ANTARFUNGSI", brf.CrossFunction.Items, lookups?.CrossFunctionQuestions);
        AddWrapped("Jumlah Pengguna Solusi", brf.CrossFunction.UserCountRange);

        // 6. Estimasi Pelaksanaan & Komentar
        AddHeading("6. ESTIMASI PELAKSANAAN & KOMENTAR");
        AddWrapped("Usulan Target", brf.Estimation.TargetQuarter.HasValue ? $"Q{brf.Estimation.TargetQuarter} {brf.Estimation.TargetYear}" : "-");
        AddWrapped("Dana yang Dapat Digunakan", brf.Estimation.AvailableBudget.HasValue
            ? $"Rp {brf.Estimation.AvailableBudget.Value.ToString("N0", CultureInfo.GetCultureInfo("id-ID"))}"
            : "-");
        AddWrapped("Komentar Tambahan", brf.AdditionalComments);

        // 7. Kesimpulan & Rekomendasi
        if (!string.IsNullOrWhiteSpace(brf.Conclusion.Category) || !string.IsNullOrWhiteSpace(brf.Conclusion.Recommendation))
        {
            AddHeading("7. KESIMPULAN & REKOMENDASI (BUSINESS SOLUTION)");
            AddWrapped("Kategori Requirement", brf.Conclusion.Category);
            AddWrapped("Catatan Kategori", brf.Conclusion.CategoryNote);
            AddWrapped("Rekomendasi", brf.Conclusion.Recommendation);
        }

        // 8. Penilaian
        if (score is not null || brf.TotalScore.HasValue)
        {
            AddHeading("8. HASIL PENILAIAN");
            if (score is not null)
            {
                foreach (var entry in score.Entries)
                {
                    AddWrapped($"- {entry.CriterionName} (Bobot {entry.Weight:0.##}%)", $"Nilai {entry.Value}/{entry.MaxValue} | Catatan: {OrDash(entry.Note)}");
                }
                AddWrapped("Catatan Penilaian", score.Note);
                AddWrapped("Dinilai Oleh", $"{score.ScoredBy} ({score.ScoredAt.ToLocalTime():dd MMM yyyy HH:mm})");
            }
            lines.Add(new PdfLine($"TOTAL SKOR RESMI: {(score?.TotalScore ?? brf.TotalScore ?? 0):0.##} / 100", true, 11, 16));
        }

        // Bagi baris ke beberapa halaman
        var pageStreams = new List<string>();
        var current = new StringBuilder();
        current.AppendLine("BT");
        var y = TopY;

        foreach (var line in lines)
        {
            if (y - line.SpacingAfter < BottomY)
            {
                current.AppendLine("ET");
                pageStreams.Add(current.ToString());
                current = new StringBuilder();
                current.AppendLine("BT");
                y = TopY;
            }

            if (!string.IsNullOrEmpty(line.Text))
            {
                var font = line.Bold ? "/F2" : "/F1";
                current.AppendLine($"{font} {line.Size} Tf");
                current.AppendLine($"1 0 0 1 {MarginX} {y} Tm");
                current.AppendLine($"({EscapePdf(line.Text)}) Tj");
            }
            y -= line.SpacingAfter;
        }
        current.AppendLine("ET");
        pageStreams.Add(current.ToString());

        return AssemblePdfDocument(pageStreams);
    }

    private static byte[] AssemblePdfDocument(List<string> pageStreams)
    {
        // Objek:
        // 1: Catalog, 2: Pages, 3: Font F1 (Courier), 4: Font F2 (Courier-Bold)
        // Halaman i (0-based): Page obj = 5 + i*2, Content obj = 6 + i*2
        var objects = new List<string>();
        var pageIds = Enumerable.Range(0, pageStreams.Count).Select(i => 5 + i * 2).ToList();
        var kidsRef = string.Join(" ", pageIds.Select(id => $"{id} 0 R"));

        objects.Add("1 0 obj\n<< /Type /Catalog /Pages 2 0 R >>\nendobj\n");
        objects.Add($"2 0 obj\n<< /Type /Pages /Kids [{kidsRef}] /Count {pageStreams.Count} >>\nendobj\n");
        objects.Add("3 0 obj\n<< /Type /Font /Subtype /Type1 /BaseFont /Courier >>\nendobj\n");
        objects.Add("4 0 obj\n<< /Type /Font /Subtype /Type1 /BaseFont /Courier-Bold >>\nendobj\n");

        for (var i = 0; i < pageStreams.Count; i++)
        {
            var pageObjId = 5 + i * 2;
            var contentObjId = 6 + i * 2;
            var stream = pageStreams[i];

            objects.Add(
                $"{pageObjId} 0 obj\n<< /Type /Page /Parent 2 0 R /MediaBox [0 0 {PageWidth} {PageHeight}] " +
                $"/Contents {contentObjId} 0 R /Resources << /Font << /F1 3 0 R /F2 4 0 R >> >> >>\nendobj\n");
            objects.Add(
                $"{contentObjId} 0 obj\n<< /Length {Encoding.ASCII.GetByteCount(stream)} >>\nstream\n{stream}endstream\nendobj\n");
        }

        var pdf = new StringBuilder();
        const string header = "%PDF-1.4\n";
        pdf.Append(header);
        var currentOffset = header.Length;
        var offsets = new List<int>(objects.Count + 1) { 0 };
        foreach (var obj in objects)
        {
            offsets.Add(currentOffset);
            currentOffset += Encoding.ASCII.GetByteCount(obj);
            pdf.Append(obj);
        }

        var xrefPos = currentOffset;
        pdf.Append($"xref\n0 {objects.Count + 1}\n");
        pdf.Append("0000000000 65535 f \n");
        for (var i = 1; i < offsets.Count; i++)
        {
            pdf.Append($"{offsets[i]:D10} 00000 n \n");
        }
        pdf.Append($"trailer\n<< /Size {objects.Count + 1} /Root 1 0 R >>\nstartxref\n{xrefPos}\n%%EOF");

        return Encoding.ASCII.GetBytes(pdf.ToString());
    }

    private static IEnumerable<string> WrapText(string text, int maxLen)
    {
        if (text.Length <= maxLen)
        {
            yield return text;
            yield break;
        }

        var words = text.Split(' ', StringSplitOptions.RemoveEmptyEntries);
        var line = new StringBuilder();
        foreach (var word in words)
        {
            if (line.Length + word.Length + 1 > maxLen && line.Length > 0)
            {
                yield return line.ToString();
                line.Clear();
            }

            if (word.Length > maxLen)
            {
                if (line.Length > 0)
                {
                    yield return line.ToString();
                    line.Clear();
                }
                for (var i = 0; i < word.Length; i += maxLen)
                {
                    yield return word.Substring(i, Math.Min(maxLen, word.Length - i));
                }
            }
            else
            {
                if (line.Length > 0) line.Append(' ');
                line.Append(word);
            }
        }

        if (line.Length > 0)
        {
            yield return line.ToString();
        }
    }

    private static string OrDash(string? s) => string.IsNullOrWhiteSpace(s) ? "-" : s;

    private static string EscapePdf(string s)
    {
        var sb = new StringBuilder(s.Length);
        foreach (var ch in s)
        {
            if (ch is '\\' or '(' or ')')
            {
                sb.Append('\\').Append(ch);
            }
            else if (ch >= 32 && ch <= 126)
            {
                sb.Append(ch);
            }
            else
            {
                sb.Append(' ');
            }
        }
        return sb.ToString();
    }
}
