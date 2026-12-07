namespace Core.Dto;

// Один рядок вхідного файлу: товар на складі. Це лише дані, тому record.
// Id тримаємо рядком ("P-001"): саме такий тип ключа знадобиться сховищу на тижні 5.
// Note і Status можуть бути відсутніми, тому лише вони nullable.
// Status — рядок ("Active", "Blocked", "Discontinued"); якщо його немає, товар активний.
public record ProductDto(
    string Id, string Sku, string Name, string Unit, int Quantity, string? Note = null, string? Status = null);
