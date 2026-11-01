using System.Text;
using Core.Dto;
using Core.Import;

Console.OutputEncoding = Encoding.UTF8;

// Аргументи: шлях до файлу (інакше data/sample.csv) і необов'язковий прапорець --catalog
// (файл з рядками двох видів: P — товар, W — склад).
bool useCatalog = args.Contains("--catalog");
string path = args.FirstOrDefault(a => !a.StartsWith("--")) ?? Path.Combine("data", "sample.csv");

if (!File.Exists(path))
{
    Console.WriteLine($"Файл не знайдено: {Path.GetFullPath(path)}");
    return 1;
}

try
{
    return useCatalog ? RunCatalog(path) : RunProducts(path);
}
catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
{
    Console.WriteLine($"Не вдалося прочитати файл {Path.GetFullPath(path)}: {ex.Message}");
    return 2;
}

static int RunProducts(string file)
{
    // Імпортер обирається за розширенням файлу.
    ImportResult<ProductDto>? result = Path.GetExtension(file).ToLowerInvariant() switch
    {
        ".csv" => ProductCsvImporter.Load(file),
        ".json" => ProductJsonImporter.Load(file),
        _ => null
    };

    if (result is null)
    {
        Console.WriteLine($"Непідтримуване розширення '{Path.GetExtension(file)}': очікую .csv або .json");
        return 2;
    }

    Console.WriteLine($"Завантажено записів: {result.Items.Count}");
    foreach (ProductDto p in result.Items.Take(5))
        Console.WriteLine($"  {p.Id,-6} {p.Sku,-10} {p.Name,-26} {p.Quantity,5} {p.Unit}");

    if (result.Errors.Count > 0)
    {
        Console.WriteLine($"Пропущено рядків: {result.Errors.Count}");
        PrintErrors(result.Errors);
    }

    Console.WriteLine($"Статистика: {result.Stats}");
    return 0;
}

static int RunCatalog(string file)
{
    CatalogImportResult result = CatalogCsvImporter.Load(file);

    Console.WriteLine($"Товарів: {result.Products.Count}, складів: {result.Warehouses.Count}");
    foreach (ProductDto p in result.Products)
        Console.WriteLine($"  P {p.Id,-6} {p.Sku,-10} {p.Name,-26} {p.Quantity,5} {p.Unit}");
    foreach (WarehouseDto w in result.Warehouses)
        Console.WriteLine($"  W {w.Id,-6} {w.Name,-26} {w.City}");

    if (result.Errors.Count > 0)
    {
        Console.WriteLine($"Пропущено рядків: {result.Errors.Count}");
        PrintErrors(result.Errors);
    }

    return 0;
}

static void PrintErrors(IReadOnlyList<string> errors)
{
    foreach (string e in errors)
        Console.WriteLine($"  ! {e}");
}
