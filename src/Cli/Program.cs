using System.Text;
using Cli;
using Core;
using Core.Abstractions;
using Core.Domain;
using Core.Dto;
using Core.Import;
using Core.Services;
using Core.Storage;

Console.OutputEncoding = Encoding.UTF8;

// Режими запуску:
//   без аргументів або з --file / --cache / --factory — сценарій лабораторної 5 (сервіс + сховище);
//   --lab4     сценарії доменної моделі (лабораторна 4);
//   файл або --catalog / --domain — імпорт файлу (лабораторна 3). Прапорці імпорту:
//     --catalog  файл з рядками двох видів: P — товар, W — склад;
//     --domain   після імпорту перетворити записи на сутності Product.
if (args.Contains("--lab4"))
{
    RunDomainDemo();
    return 0;
}

bool useCatalog = args.Contains("--catalog");
bool useDomain = args.Contains("--domain");
bool hasFileArgument = args.Any(a => !a.StartsWith("--"));

if (!hasFileArgument && !useCatalog && !useDomain)
{
    RunStoreScenario(args);
    return 0;
}

string path = args.FirstOrDefault(a => !a.StartsWith("--")) ?? Path.Combine("data", "sample.csv");

if (!File.Exists(path))
{
    Console.WriteLine($"Файл не знайдено: {Path.GetFullPath(path)}");
    return 1;
}

try
{
    return useCatalog ? RunCatalog(path) : RunProducts(path, useDomain);
}
catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
{
    Console.WriteLine($"Не вдалося прочитати файл {Path.GetFullPath(path)}: {ex.Message}");
    return 2;
}

// Лабораторна 5. Це composition root: єдине місце, де створюються конкретні сховища
// і де їх передають у сервіс. Сервіс бачить лише інтерфейс ICatalogStore.
static void RunStoreScenario(string[] cliArgs)
{
    bool useFile = cliArgs.Contains("--file");
    bool useCache = cliArgs.Contains("--cache");
    bool useFactory = cliArgs.Contains("--factory");
    string dataPath = Path.Combine(AppContext.BaseDirectory, "data", "catalog.json");

    ICatalogStore store;
    if (useFactory)
    {
        store = StoreFactory.Create(cliArgs); // варіант з фабрикою (додаткове завдання)
    }
    else
    {
        ICatalogStore baseStore = useFile
            ? new FileCatalogStore(dataPath)
            : new InMemoryCatalogStore(SampleData.Products());
        store = useCache ? new CachingCatalogStore(baseStore) : baseStore;
    }

    var service = new CatalogService(store);

    Console.WriteLine($"Сховище: {store.GetType().Name}");
    if (useFile)
        Console.WriteLine($"Файл даних: {dataPath}");

    Console.WriteLine();
    Console.WriteLine("=== Сценарій 1: додати, прийняти, видати, знайти ===");
    Product created = service.Add("SKU-101", "Кабель UTP cat6", "м", 50);
    Console.WriteLine($"Додано: {created}");
    service.Receive(created.Id, 25);
    Console.WriteLine($"Після приходу 25: {service.Find(created.Id)}");
    service.Issue(created.Id, 10);
    Console.WriteLine($"Після видачі 10: {service.Find(created.Id)}");

    Console.WriteLine();
    Console.WriteLine($"=== Список ({service.All().Count}) ===");
    foreach (Product p in service.All())
        Console.WriteLine($"  {p.Id,-8} {p.Sku,-10} {p.Name,-26} {p.Quantity,5} {p.Unit}");

    Console.WriteLine();
    Console.WriteLine("=== Пошук за умовою (Func<Product, bool>): залишок менше 40 ===");
    foreach (Product p in service.Search(x => x.Quantity < 40))
        Console.WriteLine($"  {p}");

    Console.WriteLine();
    Console.WriteLine("=== Сценарій 2: відмови ===");
    TryDo("дубль id", () => store.Add(Product.Create(created.Id, "SKU-102", "Дублікат", "шт", 1)));
    TryDo("прийом на неіснуючий id", () => service.Receive("NO-SUCH", 5));
    TryDo("видача більша за залишок", () => service.Issue(created.Id, 1000));

    Console.WriteLine();
    Console.WriteLine("=== Місткість складу: список товарів сервіс бере зі сховища сам ===");
    Warehouse warehouse = Warehouse.Create("W-01", "Центральний склад", "шт", 200);
    Product[] seed =
    [
        Product.Create("P-001", "SKU-001", "Цемент М400 25кг", "шт", 120),
        Product.Create("P-004", "SKU-004", "Фарба водоемульсійна 10л", "шт", 36)
    ];
    var warehouseService = new CatalogService(new InMemoryCatalogStore(seed));
    Console.WriteLine(warehouse);
    warehouseService.ReceiveWithCapacity(warehouse, "P-004", 40);
    Console.WriteLine(warehouseService.Find("P-004"));
    TryDo("перевищення місткості", () => warehouseService.ReceiveWithCapacity(warehouse, "P-001", 10));
    Console.WriteLine(warehouseService.Find("P-001"));

    if (store is CachingCatalogStore caching)
    {
        Console.WriteLine();
        Console.WriteLine($"Кеш: звернень до внутрішнього сховища = {caching.InnerReads}");
    }
}

static void RunDomainDemo()
{
    Console.WriteLine("=== Сценарій 1: успіх ===");
    Product product = Product.Create("P-001", "sku-001", "Цемент М400 25кг", "шт", 100);
    Console.WriteLine(product);
    product.RegisterArrival(50);
    Console.WriteLine(product);
    product.Issue(30);
    Console.WriteLine(product);
    PrintMovements(product);

    Console.WriteLine();
    Console.WriteLine("=== Сценарій 2: порушення інваріантів ===");
    TryDo("порожній ідентифікатор", () => Product.Create("", "SKU-002", "Пісок", "т", 10));
    TryDo("порожній SKU", () => Product.Create("P-002", "   ", "Пісок", "т", 10));
    TryDo("порожня назва", () => Product.Create("P-002", "SKU-002", "", "т", 10));
    TryDo("порожня одиниця виміру", () => Product.Create("P-002", "SKU-002", "Пісок", "", 10));
    TryDo("від'ємний залишок", () => Product.Create("P-003", "SKU-003", "Цегла", "шт", -5));
    TryDo("прихід 0 одиниць", () => product.RegisterArrival(0));
    TryDo("видача -10 одиниць", () => product.Issue(-10));
    TryDo("видача більша за залишок", () => product.Issue(1000));
    TryDo("переповнення залишку", () => product.RegisterArrival(int.MaxValue));

    Console.WriteLine();
    Console.WriteLine("Стан після всіх відмов не змінився:");
    Console.WriteLine(product);
    PrintMovements(product);

    Console.WriteLine();
    Console.WriteLine("=== ToDto / FromDto ===");
    ProductDto dto = product.ToDto();
    Console.WriteLine(dto);
    Console.WriteLine(Product.FromDto(dto));
    Console.WriteLine(Product.FromDto(dto with { Status = "Blocked" }));
    TryDo("пошкоджений DTO", () => Product.FromDto(dto with { Quantity = -5 }));
    TryDo("невідомий стан у DTO", () => Product.FromDto(dto with { Status = "Lost" }));
    TryDo("знятий з обліку із залишком", () => Product.FromDto(dto with { Status = "Discontinued" }));

    RunStatusDemo();
    RunWarehouseDemo();
}

static void RunStatusDemo()
{
    Console.WriteLine();
    Console.WriteLine("=== Стани товару ===");
    Product paint = Product.Create("P-004", "SKU-004", "Фарба водоемульсійна 10л", "шт", 36);
    paint.Block();
    Console.WriteLine(paint);
    TryDo("видача заблокованого", () => paint.Issue(1));
    TryDo("повторне блокування", () => paint.Block());
    paint.Unblock();
    TryDo("зняття з обліку із залишком", () => paint.Discontinue());
    paint.Issue(36);
    paint.Discontinue();
    Console.WriteLine(paint);
    TryDo("прихід знятого з обліку", () => paint.RegisterArrival(10));
    TryDo("повернення знятого з обліку", () => paint.Unblock());
}

static void RunWarehouseDemo()
{
    Console.WriteLine();
    Console.WriteLine("=== Правило на кілька сутностей: місткість складу ===");
    Warehouse warehouse = Warehouse.Create("W-01", "Центральний склад", "шт", 200);
    Product cement = Product.Create("P-001", "SKU-001", "Цемент М400 25кг", "шт", 120);
    Product paint = Product.Create("P-004", "SKU-004", "Фарба водоемульсійна 10л", "шт", 36);
    Product[] stored = [cement, paint];
    Console.WriteLine(warehouse);

    WarehouseService.Receive(warehouse, stored, paint, 40);
    Console.WriteLine(paint);
    TryDo("перевищення місткості", () => WarehouseService.Receive(warehouse, stored, cement, 10));
    Console.WriteLine(cement);
}

static void PrintMovements(Product product)
{
    Console.WriteLine($"Рухів у журналі: {product.Movements.Count}");
    foreach (StockMovement m in product.Movements)
        Console.WriteLine($"  {m}");
}

// Виконує дію, яка має порушити правило, і друкує лише тип і повідомлення, без stack trace.
static void TryDo(string title, Action action)
{
    try
    {
        action();
        Console.WriteLine($"  {title}: виняток НЕ спрацював — інваріант відсутній!");
    }
    catch (Exception ex) when (ex is ArgumentException or InvalidOperationException)
    {
        Console.WriteLine($"  {title}: {ex.GetType().Name} — {ex.Message}");
    }
}

static int RunProducts(string file, bool toDomain)
{
    // Імпортер обирається за розширенням файлу.
    ImportResult<ProductDto>? result = Path.GetExtension(file).ToLowerInvariant() switch
    {
        ".csv" => ProductCsvImporter.Load(file),
        ".json" => ProductJsonImporter.Load(file),
        _ => null
    };

    if (result is null)
    {
        Console.WriteLine($"Непідтримуване розширення '{Path.GetExtension(file)}': очікую .csv або .json");
        return 2;
    }

    if (toDomain)
    {
        PrintDomain(ProductDomainMapper.ToDomain(result));
        return 0;
    }

    Console.WriteLine($"Завантажено записів: {result.Items.Count}");
    foreach (ProductDto p in result.Items.Take(5))
        Console.WriteLine($"  {p.Id,-6} {p.Sku,-10} {p.Name,-26} {p.Quantity,5} {p.Unit}");

    if (result.Errors.Count > 0)
    {
        Console.WriteLine($"Пропущено рядків: {result.Errors.Count}");
        PrintErrors(result.Errors);
    }

    Console.WriteLine($"Статистика: {result.Stats}");
    return 0;
}

static void PrintDomain(ImportResult<Product> result)
{
    Console.WriteLine($"Створено сутностей: {result.Items.Count}");
    foreach (Product p in result.Items)
        Console.WriteLine($"  {p}");

    if (result.Errors.Count > 0)
    {
        Console.WriteLine($"Відхилено записів: {result.Errors.Count}");
        PrintErrors(result.Errors);
    }

    Console.WriteLine($"Статистика: {result.Stats}");
}

static int RunCatalog(string file)
{
    CatalogImportResult result = CatalogCsvImporter.Load(file);

    Console.WriteLine($"Товарів: {result.Products.Count}, складів: {result.Warehouses.Count}");
    foreach (ProductDto p in result.Products)
        Console.WriteLine($"  P {p.Id,-6} {p.Sku,-10} {p.Name,-26} {p.Quantity,5} {p.Unit}");
    foreach (WarehouseDto w in result.Warehouses)
        Console.WriteLine($"  W {w.Id,-6} {w.Name,-26} {w.City}");

    if (result.Errors.Count > 0)
    {
        Console.WriteLine($"Пропущено рядків: {result.Errors.Count}");
        PrintErrors(result.Errors);
    }

    return 0;
}

static void PrintErrors(IReadOnlyList<string> errors)
{
    foreach (string e in errors)
        Console.WriteLine($"  ! {e}");
}
