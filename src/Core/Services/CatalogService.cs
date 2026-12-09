using Core.Abstractions;
using Core.Domain;

namespace Core.Services;

// Бізнес-операції над каталогом. Сервіс залежить лише від інтерфейсу ICatalogStore:
// який саме клас стоїть за ним, вирішує composition root (Program.cs).
public sealed class CatalogService(ICatalogStore store)
{
    private readonly ICatalogStore _store = store ?? throw new ArgumentNullException(nameof(store));

    public Product Add(string sku, string name, string unit, int quantity)
    {
        var product = Product.Create(Guid.NewGuid().ToString("N")[..8], sku, name, unit, quantity);
        _store.Add(product); // інваріанти вже перевірив Product.Create
        return product;
    }

    public void Receive(string id, int quantity)
    {
        var product = GetOrThrow(id);
        product.RegisterArrival(quantity); // метод сутності з тижня 4
        _store.Update(product);
    }

    // Прихід з перевіркою місткості складу. Список товарів сервіс бере зі сховища сам
    // (на тижні 4 його передавав той, хто викликає WarehouseService).
    public void ReceiveWithCapacity(Warehouse warehouse, string id, int quantity)
    {
        ArgumentNullException.ThrowIfNull(warehouse);
        var product = GetOrThrow(id);
        WarehouseService.Receive(warehouse, _store.List(), product, quantity);
        _store.Update(product);
    }

    public void Issue(string id, int quantity)
    {
        var product = GetOrThrow(id);
        product.Issue(quantity);
        _store.Update(product);
    }

    public IReadOnlyList<Product> All() => _store.List();

    public Product? Find(string id) => _store.GetById(id);

    // Додаткове завдання: умову пошуку передає той, хто викликає (підготовка до LINQ, тижні 6-7).
    public IReadOnlyList<Product> Search(Func<Product, bool> predicate)
    {
        ArgumentNullException.ThrowIfNull(predicate);
        return _store.List().Where(predicate).ToList();
    }

    private Product GetOrThrow(string id) =>
        _store.GetById(id)
        ?? throw new InvalidOperationException($"Немає запису з id={id}.");
}
