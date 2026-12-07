using Core.Domain;
using Core.Dto;

namespace Core.Import;

// Додаткове завдання лабораторної 4: з результату імпорту отримати сутності.
// Та сама ідея «дані + помилки»: запис, що порушує інваріант, потрапляє в Errors, а решта обробляється далі.
public static class ProductDomainMapper
{
    public static ImportResult<Product> ToDomain(ImportResult<ProductDto> imported)
    {
        var products = new List<Product>();
        var errors = new List<string>(imported.Errors);

        foreach (ProductDto dto in imported.Items)
        {
            try
            {
                products.Add(Product.FromDto(dto));
            }
            // InvalidOperationException: наприклад, знятий з обліку товар із ненульовим залишком.
            catch (Exception ex) when (ex is ArgumentException or InvalidOperationException)
            {
                errors.Add($"запис id='{dto.Id}', sku='{dto.Sku}': {ex.Message}");
            }
        }

        return new ImportResult<Product>(products, errors);
    }
}
