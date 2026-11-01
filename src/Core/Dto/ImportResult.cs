namespace Core.Dto;

// Результат імпорту: успішно прочитані дані РАЗОМ із помилками (а не виняток на першій помилці).
// Поля оголошено як IReadOnlyList: хто отримав результат, не може дописувати туди власні рядки.
public sealed record ImportResult<T>(IReadOnlyList<T> Items, IReadOnlyList<string> Errors)
{
    // Статистика обчислюється з Items і Errors, окремо її не зберігаємо.
    public ImportStats Stats => new(Items.Count + Errors.Count, Items.Count, Errors.Count);
}
