using Core.Abstractions;
using Core.Domain;

namespace Core.Storage;

// Декоратор (додаткове завдання): приймає будь-яке інше сховище, сам теж є сховищем.
// Читання обслуговує з власного кешу, запис передає внутрішньому сховищу і оновлює кеш.
// Сервіс про декоратор нічого не знає: для нього це просто ICatalogStore.
public sealed class CachingCatalogStore(ICatalogStore inner) : ICatalogStore
{
    private readonly ICatalogStore _inner = inner ?? throw new ArgumentNullException(nameof(inner));
    private readonly Dictionary<string, Product> _cache = new(StringComparer.OrdinalIgnoreCase);
    private bool _loaded;

    // Скільки разів кеш звертався до внутрішнього сховища за читанням (для демонстрації).
    public int InnerReads { get; private set; }

    private void EnsureLoaded()
    {
        if (_loaded) return;
        InnerReads++;
        foreach (var p in _inner.List())
            _cache[p.Id] = p;
        _loaded = true;
    }

    public IReadOnlyList<Product> List()
    {
        EnsureLoaded();
        return _cache.Values.ToList();
    }

    public Product? GetById(string id)
    {
        EnsureLoaded();
        return _cache.GetValueOrDefault(id);
    }

    public void Add(Product item)
    {
        ArgumentNullException.ThrowIfNull(item);
        EnsureLoaded();
        _inner.Add(item); // дубль id кине виняток тут, і кеш лишиться без змін
        _cache[item.Id] = item;
    }

    public void Update(Product item)
    {
        EnsureLoaded();
        _inner.Update(item);
        _cache[item.Id] = item;
    }

    public bool Remove(string id)
    {
        EnsureLoaded();
        bool removed = _inner.Remove(id);
        if (removed) _cache.Remove(id);
        return removed;
    }
}
