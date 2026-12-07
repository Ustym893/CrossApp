namespace Core.Domain;

// Стан товару. Допустимі переходи перевіряє Product.ChangeStatus.
public enum ProductStatus
{
    Active,        // приймається і видається
    Blocked,       // приймається, але не видається
    Discontinued   // знятий з обліку: кінцевий стан
}
