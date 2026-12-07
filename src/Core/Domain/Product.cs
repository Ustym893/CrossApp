using Core.Dto;

namespace Core.Domain;

// Головна сутність домену «Склад»: товар із залишком.
// Стан змінюється лише методами класу, і кожен спочатку перевіряє, а потім змінює.
public sealed class Product
{
    private int _quantity;
    private readonly List<StockMovement> _movements = [];

    public string Id { get; }
    public string Sku { get; }
    public string Name { get; }
    public string Unit { get; }
    public string? Note { get; }
    public int Quantity => _quantity;
    public ProductStatus Status { get; private set; } = ProductStatus.Active;

    // Журнал рухів товару: назовні лише для читання.
    public IReadOnlyList<StockMovement> Movements => _movements.AsReadOnly();

    private Product(string id, string sku, string name, string unit, int quantity, string? note)
    {
        Id = id;
        Sku = sku;
        Name = name;
        Unit = unit;
        _quantity = quantity;
        Note = note;
    }

    // Єдиний спосіб створити товар: усі аргументи перевіряються ДО створення.
    public static Product Create(string id, string sku, string name, string unit, int quantity, string? note = null)
    {
        if (string.IsNullOrWhiteSpace(id))
            throw new ArgumentException("Ідентифікатор товару обов'язковий", nameof(id));
        if (string.IsNullOrWhiteSpace(sku))
            throw new ArgumentException("SKU не може бути порожнім", nameof(sku));
        if (string.IsNullOrWhiteSpace(name))
            throw new ArgumentException("Назва товару не може бути порожньою", nameof(name));
        if (string.IsNullOrWhiteSpace(unit))
            throw new ArgumentException("Одиниця виміру не може бути порожньою", nameof(unit));
        if (quantity < 0)
            throw new ArgumentOutOfRangeException(nameof(quantity), quantity,
                "Початковий залишок не може бути від'ємним");

        return new Product(
            id.Trim(),
            sku.Trim().ToUpperInvariant(),
            name.Trim(),
            unit.Trim(),
            quantity,
            string.IsNullOrWhiteSpace(note) ? null : note.Trim());
    }

    // Прихід товару на склад.
    public void RegisterArrival(int amount)
    {
        if (amount <= 0)
            throw new ArgumentOutOfRangeException(nameof(amount), amount,
                "Кількість приходу має бути більшою за нуль");
        if (Status == ProductStatus.Discontinued)
            throw new InvalidOperationException(
                $"Не можна прийняти {amount}: товар {Sku} знятий з обліку");
        // Без цієї перевірки int «перескочив» би у від'ємні числа.
        if (amount > int.MaxValue - _quantity)
            throw new InvalidOperationException(
                $"Не можна прийняти {amount}: залишок {Sku} = {_quantity}, сума перевищить {int.MaxValue}");

        ApplyMovement(MovementKind.Arrival, amount, _quantity + amount);
    }

    // Видача товару зі складу.
    public void Issue(int amount)
    {
        if (amount <= 0)
            throw new ArgumentOutOfRangeException(nameof(amount), amount,
                "Кількість видачі має бути більшою за нуль");
        if (Status != ProductStatus.Active)
            throw new InvalidOperationException(
                $"Не можна видати {amount}: товар {Sku} {Describe(Status)}");
        if (amount > _quantity)
            throw new InvalidOperationException(
                $"Не можна видати {amount}: залишок {Sku} = {_quantity}");

        ApplyMovement(MovementKind.Issue, amount, _quantity - amount);
    }

    public void Block() => ChangeStatus(ProductStatus.Blocked);

    public void Unblock() => ChangeStatus(ProductStatus.Active);

    public void Discontinue() => ChangeStatus(ProductStatus.Discontinued);

    // Мапінг у формат даних (лабораторна 3) і назад. Журнал рухів у DTO не входить.
    public ProductDto ToDto() => new(Id, Sku, Name, Unit, Quantity, Note, Status.ToString());

    // Відновлення йде через Create і ті самі переходи станів, тобто з тими самими перевірками.
    public static Product FromDto(ProductDto dto)
    {
        ArgumentNullException.ThrowIfNull(dto);

        ProductStatus status = dto.Status switch
        {
            null or "Active" => ProductStatus.Active,
            "Blocked" => ProductStatus.Blocked,
            "Discontinued" => ProductStatus.Discontinued,
            _ => throw new ArgumentException($"Невідомий стан товару '{dto.Status}'", nameof(dto))
        };

        Product product = Create(dto.Id, dto.Sku, dto.Name, dto.Unit, dto.Quantity, dto.Note);
        if (status != ProductStatus.Active)
            product.ChangeStatus(status);
        return product;
    }

    public override string ToString() =>
        $"{Id} [{Sku}] {Name} — {Quantity} {Unit}" +
        (Status == ProductStatus.Active ? "" : $" ({Describe(Status)})");

    // Таблиця допустимих переходів: усе, чого тут немає, заборонено.
    private void ChangeStatus(ProductStatus target)
    {
        bool allowed = (Status, target) switch
        {
            (ProductStatus.Active, ProductStatus.Blocked) => true,
            (ProductStatus.Blocked, ProductStatus.Active) => true,
            (ProductStatus.Active or ProductStatus.Blocked, ProductStatus.Discontinued) => true,
            _ => false
        };

        if (!allowed)
            throw new InvalidOperationException(
                $"Товар {Sku}: перехід зі стану «{Describe(Status)}» у стан «{Describe(target)}» неможливий");
        if (target == ProductStatus.Discontinued && _quantity > 0)
            throw new InvalidOperationException(
                $"Не можна зняти з обліку товар {Sku}: залишок = {_quantity}");

        Status = target;
    }

    private static string Describe(ProductStatus status) => status switch
    {
        ProductStatus.Active => "активний",
        ProductStatus.Blocked => "заблокований",
        ProductStatus.Discontinued => "знятий з обліку",
        _ => status.ToString()
    };

    // Єдине місце, де змінюється стан (на тижні 6 тут з'явиться доменна подія).
    private void ApplyMovement(MovementKind kind, int amount, int newQuantity)
    {
        _quantity = newQuantity;
        _movements.Add(new StockMovement(kind, amount, newQuantity));
    }
}
