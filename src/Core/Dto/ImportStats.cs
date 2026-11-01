using System.Globalization;

namespace Core.Dto;

// Статистика імпорту одним рядком (додаткове завдання 3): усього / прийнято / пропущено / % помилок.
public sealed record ImportStats(int Total, int Accepted, int Skipped)
{
    public double ErrorPercent => Total == 0 ? 0 : 100.0 * Skipped / Total;

    // InvariantCulture: "23.1%" однаково на будь-якій системі, а не "23,1%" на українській локалі.
    public override string ToString() =>
        string.Create(
            CultureInfo.InvariantCulture,
            $"усього {Total} / прийнято {Accepted} / пропущено {Skipped} / помилок {ErrorPercent:F1}%");
}
