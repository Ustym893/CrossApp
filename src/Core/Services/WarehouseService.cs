using Core.Domain;

namespace Core.Services;

// Правило, яке охоплює кілька сутностей: сумарний залишок товарів не перевищує місткість складу.
// Product не бачить інших товарів, а Warehouse їх не зберігає, тому перевірка живе в сервісі.
// На тижні 5 список stored сервіс братиме зі сховища, а не отримуватиме від того, хто викликає.
public static class WarehouseService
{
    public static void Receive(Warehouse warehouse, IReadOnlyList<Product> stored, Product product, int amount)
    {
        ArgumentNullException.ThrowIfNull(warehouse);
        ArgumentNullException.ThrowIfNull(stored);
        ArgumentNullException.ThrowIfNull(product);

        if (amount <= 0)
            throw new ArgumentOutOfRangeException(nameof(amount), amount,
                "Кількість приходу має бути більшою за нуль");
        if (!stored.Contains(product))
            throw new ArgumentException($"Товар {product.Sku} не обліковується на складі {warehouse.Id}", nameof(product));
        if (stored.Any(p => p.Unit != warehouse.Unit))
            throw new ArgumentException($"Склад {warehouse.Id} приймає лише товари з одиницею '{warehouse.Unit}'", nameof(stored));

        // long, щоб сума кількох великих залишків не переповнила int.
        long occupied = stored.Sum(p => (long)p.Quantity);
        if (occupied + amount > warehouse.Capacity)
            throw new InvalidOperationException(
                $"Не можна прийняти {amount} {warehouse.Unit}: на складі {warehouse.Id} зайнято {occupied} із {warehouse.Capacity}");

        // Усі перевірки пройдено: стан змінює сам товар.
        product.RegisterArrival(amount);
    }
}
