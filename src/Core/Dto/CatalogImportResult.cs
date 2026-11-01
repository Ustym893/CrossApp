namespace Core.Dto;

// Результат імпорту файлу з рядками двох видів (додаткове завдання 2): два списки різних типів і спільні помилки.
public sealed record CatalogImportResult(
    IReadOnlyList<ProductDto> Products,
    IReadOnlyList<WarehouseDto> Warehouses,
    IReadOnlyList<string> Errors);
