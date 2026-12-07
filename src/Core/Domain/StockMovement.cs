namespace Core.Domain;

public enum MovementKind
{
    Arrival,
    Issue
}

// Запис журналу: один успішний рух товару. Після створення не змінюється.
// Конструктор internal: зовнішній код не може вигадати рух, якого не було.
public sealed class StockMovement
{
    public MovementKind Kind { get; }
    public int Amount { get; }
    public int QuantityAfter { get; }

    internal StockMovement(MovementKind kind, int amount, int quantityAfter)
    {
        Kind = kind;
        Amount = amount;
        QuantityAfter = quantityAfter;
    }

    public override string ToString() =>
        $"{(Kind == MovementKind.Arrival ? "прихід +" : "видача -")}{Amount}, залишок {QuantityAfter}";
}
