using Core.Domain;

namespace Core;

// Початкові дані для демонстрації (режим без --file) і для LINQ-звітів на тижні 7.
// Кожен виклик повертає нові об'єкти, тому сховища не ділять між собою спільний стан.
public static class SampleData
{
    public static IEnumerable<Product> Products() =>
    [
        Product.Create("P-001", "SKU-001", "Цемент М400 25кг", "шт", 120),
        Product.Create("P-002", "SKU-002", "Пісок будівельний", "т", 18),
        Product.Create("P-003", "SKU-003", "Цегла червона", "шт", 4200),
        Product.Create("P-004", "SKU-004", "Фарба водоемульсійна 10л", "шт", 36),
        Product.Create("P-005", "SKU-005", "Шпаклівка фінішна", "кг", 250),
        Product.Create("P-006", "SKU-006", "Кабель ВВГ 3x2.5", "м", 300),
        Product.Create("P-007", "SKU-007", "Труба ПВХ 50мм", "м", 150),
        Product.Create("P-008", "SKU-008", "Цвяхи 100мм", "кг", 40),
        Product.Create("P-009", "SKU-009", "Шурупи 4x40", "уп", 85),
        Product.Create("P-010", "SKU-010", "Плитка керамічна 30x30", "м2", 96),
        Product.Create("P-011", "SKU-011", "Гіпсокартон 12.5мм", "шт", 64),
        Product.Create("P-012", "SKU-012", "Клей для плитки 25кг", "шт", 48),
        Product.Create("P-013", "SKU-013", "Ґрунтовка 5л", "шт", 22),
        Product.Create("P-014", "SKU-014", "Шпаклівка стартова 20кг", "шт", 31),
        Product.Create("P-015", "SKU-015", "Перфоратор", "шт", 6),
        Product.Create("P-016", "SKU-016", "Кутова шліфмашина", "шт", 9),
        Product.Create("P-017", "SKU-017", "Рукавиці робочі", "пар", 200),
        Product.Create("P-018", "SKU-018", "Лампа LED 10Вт", "шт", 150)
    ];
}
