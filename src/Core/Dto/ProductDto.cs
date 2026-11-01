namespace Core.Dto;

// Один рядок вхідного файлу: товар на складі. Це лише дані, тому record.
// Id тримаємо рядком ("P-001"): саме такий тип ключа знадобиться сховищу на тижні 5.
// Note — єдине поле, яке справді може бути відсутнім, тому лише воно nullable.
public record ProductDto(string Id, string Sku, string Name, string Unit, int Quantity, string? Note = null);
