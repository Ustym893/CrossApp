namespace Core.Domain;

// Склад з обмеженою місткістю. Вимірюється в одній одиниці, щоб не додавати тонни до штук.
// Сам склад не зберігає товарів, тому правило місткості перевіряє WarehouseService.
public sealed class Warehouse
{
    public string Id { get; }
    public string Name { get; }
    public string Unit { get; }
    public int Capacity { get; }

    private Warehouse(string id, string name, string unit, int capacity)
    {
        Id = id;
        Name = name;
        Unit = unit;
        Capacity = capacity;
    }

    public static Warehouse Create(string id, string name, string unit, int capacity)
    {
        if (string.IsNullOrWhiteSpace(id))
            throw new ArgumentException("Ідентифікатор складу обов'язковий", nameof(id));
        if (string.IsNullOrWhiteSpace(name))
            throw new ArgumentException("Назва складу не може бути порожньою", nameof(name));
        if (string.IsNullOrWhiteSpace(unit))
            throw new ArgumentException("Одиниця виміру складу не може бути порожньою", nameof(unit));
        if (capacity <= 0)
            throw new ArgumentOutOfRangeException(nameof(capacity), capacity,
                "Місткість складу має бути більшою за нуль");

        return new Warehouse(id.Trim(), name.Trim(), unit.Trim(), capacity);
    }

    public override string ToString() => $"{Id} {Name}, місткість {Capacity} {Unit}";
}
