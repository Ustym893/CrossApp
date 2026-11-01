using System.Globalization;
using System.Text;
using Core.Dto;

namespace Core.Import;

// Додаткове завдання 2: один файл, рядки різних видів за префіксом у першій колонці.
//   P;id;sku;назва;одиниця;кількість   — товар   (ProductDto)
//   W;id;назва;місто                   — склад   (WarehouseDto)
// Один switch розбирає рядок у ОДИН із двох різних типів результату (або в помилку).
public static class CatalogCsvImporter
{
    private const char Separator = ';';

    public static CatalogImportResult Load(string path)
    {
        var products = new List<ProductDto>();
        var warehouses = new List<WarehouseDto>();
        var errors = new List<string>();

        string[] lines = File.ReadAllLines(path, Encoding.UTF8);

        for (int i = 0; i < lines.Length; i++)
        {
            int number = i + 1;
            string line = lines[i];

            if (string.IsNullOrWhiteSpace(line) || line.StartsWith('#'))
                continue;

            switch (ParseLine(line))
            {
                case ProductRow product:
                    products.Add(product.Value);
                    break;
                case WarehouseRow warehouse:
                    warehouses.Add(warehouse.Value);
                    break;
                case RowFailed failed:
                    errors.Add($"рядок {number}: {failed.Reason}");
                    break;
            }
        }

        return new CatalogImportResult(products, warehouses, errors);
    }

    private static RowOutcome ParseLine(string line)
    {
        string[] parts = line.Split(Separator, StringSplitOptions.TrimEntries);

        return parts switch
        {
            // Товар: P;id;sku;назва;одиниця;кількість
            ["P" or "p", ..] when parts.Length != 6
                => new RowFailed($"товар: очікую 6 колонок, отримав {parts.Length}"),

            ["P" or "p", _, "", _, _, _] or ["P" or "p", _, _, "", _, _]
                => new RowFailed("товар: SKU або назва порожні"),

            ["P" or "p", var id, var sku, var name, var unit, var qty]
                when int.TryParse(qty, NumberStyles.Integer, CultureInfo.InvariantCulture, out int quantity) && quantity >= 0
                => new ProductRow(new ProductDto(id, sku, name, unit, quantity)),

            ["P" or "p", _, _, _, _, var qty]
                => new RowFailed($"товар: кількість '{qty}' не є невід'ємним числом"),

            // Склад: W;id;назва;місто
            ["W" or "w", ..] when parts.Length != 4
                => new RowFailed($"склад: очікую 4 колонки (W;id;назва;місто), отримав {parts.Length}"),

            ["W" or "w", var id, var name, var city]
                when id.Length > 0 && name.Length > 0 && city.Length > 0
                => new WarehouseRow(new WarehouseDto(id, name, city)),

            ["W" or "w", ..]
                => new RowFailed("склад: id, назва або місто порожні"),

            _ => new RowFailed($"невідомий префікс '{parts[0]}': очікую P або W")
        };
    }

    private abstract record RowOutcome;
    private sealed record ProductRow(ProductDto Value) : RowOutcome;
    private sealed record WarehouseRow(WarehouseDto Value) : RowOutcome;
    private sealed record RowFailed(string Reason) : RowOutcome;
}
