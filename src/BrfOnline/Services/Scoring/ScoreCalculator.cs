using BrfOnline.Models;

namespace BrfOnline.Services.Scoring;

public static class ScoreCalculator
{
    /// <summary>
    /// Menghitung total skor 0-100 dengan rumus: total = Σ (nilai / nilaiMaksimum × bobot).
    /// </summary>
    public static decimal CalculateTotal(IEnumerable<ScoreEntry> entries)
    {
        decimal total = 0;
        foreach (var entry in entries)
        {
            if (entry.MaxValue <= 0 || entry.Value <= 0)
            {
                continue;
            }

            var clampedValue = Math.Min(entry.Value, entry.MaxValue);
            total += ((decimal)clampedValue / entry.MaxValue) * entry.Weight;
        }

        return Math.Round(total, 2, MidpointRounding.AwayFromZero);
    }

    /// <summary>
    /// Memeriksa apakah definisi kriteria saat ini berbeda dari snapshot yang tersimpan pada penilaian.
    /// </summary>
    public static bool HasCriteriaChanged(BrfScore score, IReadOnlyList<ScoreCriterion> currentCriteria)
    {
        var byId = currentCriteria.ToDictionary(c => c.Id);
        foreach (var entry in score.Entries)
        {
            if (!byId.TryGetValue(entry.CriterionId, out var current) || !current.IsActive)
            {
                return true;
            }

            var currentMax = current.Levels.Count > 0 ? current.Levels.Max(l => l.Value) : 0;
            if (!string.Equals(entry.CriterionName, current.Name, StringComparison.Ordinal) ||
                entry.Weight != current.Weight ||
                entry.MaxValue != currentMax)
            {
                return true;
            }
        }

        return false;
    }
}
