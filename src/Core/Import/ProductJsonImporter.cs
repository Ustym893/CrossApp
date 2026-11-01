using System.Text;
using System.Text.Json;
using Core.Dto;

namespace Core.Import;

// Додаткове завдання 1: другий імпортер, JSON, на тих самих типах (ProductDto, ImportResult<T>).
// Кожен елемент масиву читається окремо, тому один пошкоджений елемент не зупиняє імпорт решти.
public static class ProductJsonImporter
{
    // Імена полів у JSON можуть бути в будь-якому регістрі: "sku" і "Sku" однакові.
    private static readonly JsonSerializerOptions Options = new() { PropertyNameCaseInsensitive = true };

    public static ImportResult<ProductDto> Load(string path)
    {
        var items = new List<ProductDto>();
        var errors = new List<string>();

        string json = File.ReadAllText(path, Encoding.UTF8);

        try
        {
            using JsonDocument document = JsonDocument.Parse(json);

            if (document.RootElement.ValueKind != JsonValueKind.Array)
            {
                errors.Add("очікую масив об'єктів на верхньому рівні файлу");
                return new ImportResult<ProductDto>(items, errors);
            }

            int number = 0;
            foreach (JsonElement element in document.RootElement.EnumerateArray())
            {
                number++;
                ReadElement(element, number, items, errors);
            }
        }
        catch (JsonException ex)
        {
            // Файл не є коректним JSON взагалі (розбір не почався).
            errors.Add($"некоректний JSON: {ex.Message}");
        }

        return new ImportResult<ProductDto>(items, errors);
    }

    private static void ReadElement(JsonElement element, int number, List<ProductDto> items, List<string> errors)
    {
        ProductDto? dto;
        try
        {
            dto = element.Deserialize<ProductDto>(Options);
        }
        catch (JsonException ex)
        {
            // Наприклад, "quantity": "багато" замість числа.
            errors.Add($"елемент {number}: не вдалося прочитати ({ex.Path ?? "?"})");
            return;
        }

        // Ті самі правила, що й у CSV, але патерни застосовано до об'єкта, а не до масиву рядків.
        switch (dto)
        {
            case null:
                errors.Add($"елемент {number}: порожнє значення");
                break;
            case { } row when string.IsNullOrWhiteSpace(row.Sku) || string.IsNullOrWhiteSpace(row.Name):
                errors.Add($"елемент {number}: SKU або назва порожні");
                break;
            case { Quantity: < 0 } negative:
                errors.Add($"елемент {number}: кількість {negative.Quantity} не є невід'ємним числом");
                break;
            case { } valid:
                items.Add(valid);
                break;
        }
    }
}
