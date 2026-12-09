# CrossApp

Наскрізний проєкт з крос-платформного програмування.

## Предметна область: Склад

Сутності: Product (товар), StockBatch (партія), Warehouse (склад), Movement (переміщення).

Призначення: облік залишків товарів по партіях.

## Структура solution

```text
CrossApp/
  CrossApp.slnx
  README.md
  .gitignore
  data/
    sample.csv                10 коректних рядків і 3 навмисно пошкоджені (тестові дані)
    valid.csv                 лише коректні рядки
    sample.json               ті самі дані у форматі JSON (додаткове завдання)
    mixed.csv                 рядки двох видів: P — товар, W — склад (додаткове завдання)
    domain.csv                записи, які парсер приймає, а домен відхиляє (лабораторна 4)
    (catalog.json             з'являється біля зібраної програми, у bin/.../data, під час запуску з --file; не комітиться)
  src/
    Core/
      Core.csproj             class library, net8.0;net10.0
      EnvironmentInfo.cs      інформація про середовище (лабораторна 2)
      SampleData.cs           18 початкових товарів для демонстрації (лабораторна 5)
      Abstractions/
        ICatalogStore.cs      контракт сховища: List, GetById, Add, Update, Remove (лабораторна 5)
      Storage/
        InMemoryCatalogStore.cs   сховище в пам'яті (Dictionary)
        FileCatalogStore.cs       сховище у файлі JSON: кеш + запис на диск після кожної зміни
        CachingCatalogStore.cs    декоратор з кешем над будь-яким сховищем (додаткове завдання)
      Dto/
        ProductDto.cs         record товару
        WarehouseDto.cs       record складу (додаткове завдання)
        ImportResult.cs       ImportResult<T>(Items, Errors)
        ImportStats.cs        статистика імпорту одним рядком (додаткове завдання)
        CatalogImportResult.cs
      Domain/
        Product.cs            сутність: залишок, прихід і видача, інваріанти (лабораторна 4)
        StockMovement.cs      запис журналу рухів товару
        ProductStatus.cs      стани товару (додаткове завдання)
        Warehouse.cs          склад з місткістю (додаткове завдання)
      Services/
        WarehouseService.cs   правило на кілька сутностей: місткість складу (додаткове завдання)
        CatalogService.cs     бізнес-операції над каталогом; залежить лише від ICatalogStore (лабораторна 5)
      Import/
        ProductCsvImporter.cs   Load(path) і приватний ParseLine: розбір рядка через switch
        ProductJsonImporter.cs  той самий результат із JSON (додаткове завдання)
        CatalogCsvImporter.cs   файл із префіксами P/W (додаткове завдання)
        ProductDomainMapper.cs  ImportResult<ProductDto> → сутності + помилки (лабораторна 4)
    Cli/
      Cli.csproj              консольний застосунок, ProjectReference на Core
      Program.cs              composition root (вибір сховища за аргументами), сценарії, імпорт, вивід
      StoreFactory.cs         варіант вибору сховища в окремому класі (додаткове завдання)
```

Залежність лише в один бік: **Cli → Core**. Правило проєкту: жодної бізнес-логіки в `Program.cs`. Розбір рядка файлу живе в `Core/Import`, бо його використовуватимуть сховище (тиждень 5), LINQ-звіти (тиждень 7) і тести (тиждень 8).

### Домовленості

- Namespace: `Core`, `Core.Abstractions`, `Core.Domain`, `Core.Dto`, `Core.Import`, `Core.Services`, `Core.Storage`. Скрізь file-scoped namespace (`namespace Core.Dto;`).
- `Core/Dto/` — record-типи формату даних (цей тиждень). З тижня 5 вони стануть форматом зберігання.
- `Core/Domain/` — сутності з поведінкою та інваріантами (тиждень 4).
- `Core/Abstractions/` — інтерфейси (контракти), `Core/Storage/` — реалізації сховищ (тиждень 5).
- Порожній каталог git не зберігає, тому кожен каталог створюється разом з першим типом.

## Доменна модель (лабораторна 4)

Бізнес-правила живуть у `Core/Domain`, а не в Cli. Залишок товару змінюють лише `RegisterArrival` та `Issue`, а стан: `Block`, `Unblock`, `Discontinue`.

**Інваріанти:**

- ідентифікатор товару не порожній;
- SKU не порожній (зберігається без пробілів по краях і у верхньому регістрі);
- назва товару не порожня;
- одиниця виміру не порожня;
- залишок ніколи не від'ємний: ні під час створення, ні після видачі;
- кількість приходу та видачі більша за нуль;
- не можна видати більше, ніж є на складі;
- прихід не може переповнити залишок (понад `int.MaxValue`);
- заблокований товар не видається, знятий з обліку не приймається і не видається;
- переходи між станами лише дозволені; зняти з обліку можна тільки з нульовим залишком;
- сумарний залишок товарів не перевищує місткість складу (перевіряє `WarehouseService`).

## Формат вхідного файлу

- Роздільник: крапка з комою `;` (константа `Separator` у `ProductCsvImporter`). Кому не використовуємо, бо вона трапляється в назвах товарів.
- Колонки (рівно 5): `id;sku;name;unit;quantity`. `Id` — рядок виду `P-001`.
- Перший рядок може бути заголовком (починається з `id`, регістр не важливий) — його пропускають. Файл без заголовка теж читається.
- Порожні рядки (зокрема наприкінці файлу) і рядки, що починаються з `#`, пропускаються.
- Кодування: UTF-8 (задається явно, BOM допустимий). Закінчення рядків LF і CRLF обробляються однаково.
- Числа розбираються з `CultureInfo.InvariantCulture`, тому `"12.50"` читається однаково на будь-якій локалі.
- Якщо файл збережено з комою як роздільником, кожен рядок буде пропущено з повідомленням «очікую 5 колонок, отримав 1».

## Запуск

```bash
dotnet build                                           # збірка всього solution
dotnet run --project src/Cli                           # лабораторна 5: сховище в пам'яті, сервіс, відмови
dotnet run --project src/Cli -- --file                 # те саме, але дані у файлі catalog.json (накопичуються)
dotnet run --project src/Cli -- --cache                # декоратор з кешем над обраним сховищем
dotnet run --project src/Cli -- --factory --file       # вибір сховища через StoreFactory
dotnet run --project src/Cli -- --lab4                 # сценарії доменної моделі (лабораторна 4)
dotnet run --project src/Cli -- data/sample.csv        # імпорт CSV
dotnet run --project src/Cli -- data/domain.csv --domain   # імпорт і перетворення на сутності
dotnet run --project src/Cli -- data/valid.csv         # лише коректні рядки
dotnet run --project src/Cli -- data/sample.json       # імпортер обирається за розширенням (.csv / .json)
dotnet run --project src/Cli -- data/mixed.csv --catalog   # файл із рядками P і W
dotnet run --project src/Cli -- data/nope.csv ; echo $?    # неіснуючий файл: повідомлення і код 1
```

Код завершення: `0` — імпорт виконано (навіть якщо частину рядків пропущено), `1` — файл не знайдено, `2` — непідтримуване розширення або файл не вдалося прочитати.

Вивід для `dotnet run --project src/Cli -- data/sample.csv` (кількість записів, перші 5, пропущені рядки з номерами, статистика; фактичний вивід запуску на цьому Mac):

<!-- SAMPLE_OUTPUT_START -->
```text
Завантажено записів: 10
  P-001  SKU-001    Цемент М400 25кг             120 шт
  P-002  SKU-002    Пісок будівельний             18 т
  P-003  SKU-003    Цегла червона               4200 шт
  P-004  SKU-004    Фарба водоемульсійна 10л      36 шт
  P-005  SKU-005    Шпаклівка фінішна            250 кг
Пропущено рядків: 3
  ! рядок 12: очікую 5 колонок, отримав 4
  ! рядок 13: кількість 'багато' не є невід'ємним числом
  ! рядок 14: SKU або назва порожні
Статистика: усього 13 / прийнято 10 / пропущено 3 / помилок 23.1%
```
<!-- SAMPLE_OUTPUT_END -->

## Розбір рядка: використані патерни

Метод `ParseLine` у `ProductCsvImporter` розбирає рядок через switch expression. Гілки перевіряються зверху вниз, спрацьовує перша, що збіглася.

| Патерн | Що перевіряє | Де спрацював (sample.csv) |
|---|---|---|
| `{ Length: < 5 }` | патерн властивостей і реляційний патерн: колонок менше п'яти | рядок 12 |
| `[_, "", _, _, _] or [_, _, "", _, _]` | патерн списку, константний патерн `""` і логічний `or`: порожній SKU або назва | рядок 14 |
| `[_, _, _, _, var qty] when ...` | патерн списку та охоронна умова `when`: кількість не є числом або від'ємна | рядок 13 |
| `[var id, var sku, var name, var unit, var qty]` | патерн списку з іменами: рівно 5 колонок, рядок коректний | решта рядків |
| `_` | усе інше: колонок більше п'яти | не спрацював |

`ImportResult<T>(Items, Errors)` повертає і прочитані дані, і помилки: один пошкоджений рядок не зупиняє імпорт решти. Числа розбираються через `int.TryParse` з `InvariantCulture`, а не `int.Parse`, тому нечисловий рядок дає повідомлення, а не виняток.

## Додаткові завдання лабораторної 3

1. **Імпорт JSON.** `ProductJsonImporter` на тих самих типах; Cli обирає імпортер за розширенням файлу (`.csv` / `.json`) через switch expression. Кожен елемент масиву читається окремо, тому пошкоджений елемент (`"quantity": "багато"`, порожній `sku`, від'ємна кількість) не заважає решті. Приклад: `data/sample.json`.
2. **Рядки різних видів.** `CatalogCsvImporter` розпізнає префікс у першій колонці (`P;...` — товар, `W;...` — склад). Один switch повертає або `ProductDto`, або `WarehouseDto`, або помилку. Запуск: `data/mixed.csv --catalog`.
3. **Статистика імпорту.** `ImportResult<T>.Stats` формує рядок «усього / прийнято / пропущено / % помилок» (`ImportStats`, відсоток форматується з `InvariantCulture`).

## Публікація (лабораторна 2)

```bash
# self-contained: з runtime всередині
dotnet publish src/Cli -c Release -r osx-arm64 --self-contained true

# framework-dependent: лише код і залежності
dotnet publish src/Cli -c Release -r osx-arm64 --self-contained false
```

Self-contained публікація містить код застосунку, залежності NuGet і копію .NET runtime, тому на цільовій машині runtime не потрібен, але каталог великий і прив'язаний до конкретного RID. Framework-dependent публікація містить лише код і залежності, тому каталог малий, але на машині користувача має бути встановлений сумісний .NET 10.

Для порівняння кожен варіант публікувався в окремий каталог (`-o`), бо за замовчуванням обидва режими для одного RID потрапляють в один і той самий каталог `publish`. Каталоги `bin/`, `obj/` і `publish` у репозиторій не комітяться.

<!-- PUBLISH_TABLE_START -->

Розміри каталогів publish (self-contained і framework-dependent, виміряно на цьому Mac):

| RID | Режим | Розмір publish | Файлів | Потрібен встановлений runtime |
|---|---|---|---|---|
| osx-arm64 | self-contained | 82.8 МБ | 193 | ні |
| osx-arm64 | framework-dependent | 160 КБ | 7 | так (.NET 10) |
| osx-arm64 | self-contained + single-file | 76.3 МБ | 3 | ні |
| osx-arm64 | self-contained + trimmed | 20.3 МБ | 35 | ні |
| win-x64 | self-contained | 76.9 МБ | 194 | ні |
| win-x64 | framework-dependent | 197 КБ | 7 | так (.NET 10) |

<!-- PUBLISH_TABLE_END -->

## Середовище

.NET SDK 10.0.401, macOS 27.0 (Apple M3), RID: osx-arm64, Visual Studio Code

## Звіт (лабораторна 2)

**Команди, якими створено проєкт:**

```bash
git init -b main
dotnet new gitignore
dotnet new sln -n CrossApp
mkdir src
dotnet new console -n Cli -o src/Cli -f net10.0
dotnet sln add src/Cli/Cli.csproj
dotnet build
dotnet run --project src/Cli
```

**Чому обрано домен «Склад»:** сутності чітко пов'язані між собою (товар, партія, склад, переміщення), тому на них зручно будувати Core, Api та Blazor на наступних тижнях.

**Посилання:** репозиторій https://github.com/Ustym893/CrossApp,
коміт lab01: https://github.com/Ustym893/CrossApp/commit/51b092a

**Що виявилося складним:** встановлення SDK через brew (потрібен пароль sudo) і розташування README: спочатку він опинився в каталозі src замість кореня репозиторію.

## Звіт (лабораторна 3)

**Record-типи (`src/Core/Dto`):**

| Тип | Поля | Чому nullable або ні |
|---|---|---|
| `ProductDto` | `string Id, Sku, Name, Unit; int Quantity; string? Note = null` | П'ять значень рядка файлу обов'язкові, тому не nullable: порожній SKU або назву імпортер відхиляє. `Note` єдине поле, якого може не бути, тому лише воно `string?` зі значенням null за замовчуванням. |
| `WarehouseDto` | `string Id, Name, City` | Усі три значення обов'язкові (додаткове завдання). |
| `ImportResult<T>` | `IReadOnlyList<T> Items, IReadOnlyList<string> Errors` | Обидва списки існують завжди (можуть бути порожніми), тому не nullable. |

`Id` це рядок (`"P-001"`), бо саме такий ключ очікує сховище з тижня 5.

**Фрагмент switch expression і використані патерни** описано вище, у розділі «Розбір рядка: використані патерни». **Формат файлу** (роздільник `;`, необов'язковий заголовок, кодування UTF-8) описано в розділі «Формат вхідного файлу».

**Вивід для коректного файлу** (`dotnet run --project src/Cli -- data/valid.csv`):

```text
Завантажено записів: 10
  P-001  SKU-001    Цемент М400 25кг             120 шт
  P-002  SKU-002    Пісок будівельний             18 т
  P-003  SKU-003    Цегла червона               4200 шт
  P-004  SKU-004    Фарба водоемульсійна 10л      36 шт
  P-005  SKU-005    Шпаклівка фінішна            250 кг
Статистика: усього 10 / прийнято 10 / пропущено 0 / помилок 0.0%
```

Вивід для файлу з помилками (`data/sample.csv`) наведено вище, у розділі «Запуск». Рядки 12, 13 і 14 у `sample.csv` пошкоджено навмисно як тестові дані: мало колонок, нечислова кількість, порожній SKU.

**Чому record, а не class:** рядок файлу це лише дані без власної поведінки, тому потрібні рівність за значеннями, незмінність (`init`) і копіювання через `with`, а не об'єкт зі станом і життєвим циклом.

## Звіт (лабораторна 4)

### Сутності та зв'язок між ними

```text
Product (товар із залишком)  1 ──── 0..*  StockMovement (рух: прихід або видача)
```

`Warehouse` (склад з місткістю) не зберігає товарів: список товарів складу передається в `WarehouseService` разом зі складом.

`Product` володіє журналом рухів. Запис `StockMovement` з'являється лише після успішного приходу або видачі: конструктор `internal`, а список назовні віддається як `IReadOnlyList` через `AsReadOnly()`.

### Таблиця інваріантів

| Правило | Тип винятку | Метод, у якому перевіряється |
|---|---|---|
| Ідентифікатор не порожній | `ArgumentException` | `Product.Create` |
| SKU не порожній | `ArgumentException` | `Product.Create` |
| Назва не порожня | `ArgumentException` | `Product.Create` |
| Одиниця виміру не порожня | `ArgumentException` | `Product.Create` |
| Початковий залишок не від'ємний | `ArgumentOutOfRangeException` | `Product.Create` |
| Кількість приходу більша за нуль | `ArgumentOutOfRangeException` | `Product.RegisterArrival` |
| Кількість видачі більша за нуль | `ArgumentOutOfRangeException` | `Product.Issue` |
| Не можна видати більше за залишок | `InvalidOperationException` | `Product.Issue` |
| Прихід не переповнює залишок | `InvalidOperationException` | `Product.RegisterArrival` |
| Знятий з обліку товар не приймається | `InvalidOperationException` | `Product.RegisterArrival` |
| Видається лише активний товар | `InvalidOperationException` | `Product.Issue` |
| Перехід між станами дозволений | `InvalidOperationException` | `Product.ChangeStatus` |
| З обліку знімається лише товар без залишку | `InvalidOperationException` | `Product.ChangeStatus` |
| Стан у DTO відомий | `ArgumentException` | `Product.FromDto` |
| Ідентифікатор, назва, одиниця складу не порожні | `ArgumentException` | `Warehouse.Create` |
| Місткість складу більша за нуль | `ArgumentOutOfRangeException` | `Warehouse.Create` |
| Кількість приходу на склад більша за нуль | `ArgumentOutOfRangeException` | `WarehouseService.Receive` |
| Товар обліковується на цьому складі, одиниці збігаються | `ArgumentException` | `WarehouseService.Receive` |
| Місткість складу не перевищена | `InvalidOperationException` | `WarehouseService.Receive` |

`FromDto` викликає `Create`, а стан відновлює через той самий `ChangeStatus`, тому дані проходять ті самі перевірки.

### Фрагменти коду

Фабричний метод (скорочено):

```csharp
public static Product Create(string id, string sku, string name, string unit, int quantity, string? note = null)
{
    if (string.IsNullOrWhiteSpace(sku))
        throw new ArgumentException("SKU не може бути порожнім", nameof(sku));
    if (quantity < 0)
        throw new ArgumentOutOfRangeException(nameof(quantity), quantity,
            "Початковий залишок не може бути від'ємним");
    // решта перевірок

    return new Product(id.Trim(), sku.Trim().ToUpperInvariant(), name.Trim(), unit.Trim(), quantity,
        string.IsNullOrWhiteSpace(note) ? null : note.Trim());
}
```

Метод зміни стану:

```csharp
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
```

### Вивід консолі для обох сценаріїв

`dotnet run --project src/Cli -- --lab4` (з лабораторної 5 запуск без аргументів показує сценарій сховища)

```text
=== Сценарій 1: успіх ===
P-001 [SKU-001] Цемент М400 25кг — 100 шт
P-001 [SKU-001] Цемент М400 25кг — 150 шт
P-001 [SKU-001] Цемент М400 25кг — 120 шт
Рухів у журналі: 2
  прихід +50, залишок 150
  видача -30, залишок 120

=== Сценарій 2: порушення інваріантів ===
  порожній ідентифікатор: ArgumentException — Ідентифікатор товару обов'язковий (Parameter 'id')
  порожній SKU: ArgumentException — SKU не може бути порожнім (Parameter 'sku')
  порожня назва: ArgumentException — Назва товару не може бути порожньою (Parameter 'name')
  порожня одиниця виміру: ArgumentException — Одиниця виміру не може бути порожньою (Parameter 'unit')
  від'ємний залишок: ArgumentOutOfRangeException — Початковий залишок не може бути від'ємним (Parameter 'quantity')
Actual value was -5.
  прихід 0 одиниць: ArgumentOutOfRangeException — Кількість приходу має бути більшою за нуль (Parameter 'amount')
Actual value was 0.
  видача -10 одиниць: ArgumentOutOfRangeException — Кількість видачі має бути більшою за нуль (Parameter 'amount')
Actual value was -10.
  видача більша за залишок: InvalidOperationException — Не можна видати 1000: залишок SKU-001 = 120
  переповнення залишку: InvalidOperationException — Не можна прийняти 2147483647: залишок SKU-001 = 120, сума перевищить 2147483647

Стан після всіх відмов не змінився:
P-001 [SKU-001] Цемент М400 25кг — 120 шт
Рухів у журналі: 2
  прихід +50, залишок 150
  видача -30, залишок 120

=== ToDto / FromDto ===
ProductDto { Id = P-001, Sku = SKU-001, Name = Цемент М400 25кг, Unit = шт, Quantity = 120, Note = , Status = Active }
P-001 [SKU-001] Цемент М400 25кг — 120 шт
P-001 [SKU-001] Цемент М400 25кг — 120 шт (заблокований)
  пошкоджений DTO: ArgumentOutOfRangeException — Початковий залишок не може бути від'ємним (Parameter 'quantity')
Actual value was -5.
  невідомий стан у DTO: ArgumentException — Невідомий стан товару 'Lost' (Parameter 'dto')
  знятий з обліку із залишком: InvalidOperationException — Не можна зняти з обліку товар SKU-001: залишок = 120

=== Стани товару ===
P-004 [SKU-004] Фарба водоемульсійна 10л — 36 шт (заблокований)
  видача заблокованого: InvalidOperationException — Не можна видати 1: товар SKU-004 заблокований
  повторне блокування: InvalidOperationException — Товар SKU-004: перехід зі стану «заблокований» у стан «заблокований» неможливий
  зняття з обліку із залишком: InvalidOperationException — Не можна зняти з обліку товар SKU-004: залишок = 36
P-004 [SKU-004] Фарба водоемульсійна 10л — 0 шт (знятий з обліку)
  прихід знятого з обліку: InvalidOperationException — Не можна прийняти 10: товар SKU-004 знятий з обліку
  повернення знятого з обліку: InvalidOperationException — Товар SKU-004: перехід зі стану «знятий з обліку» у стан «активний» неможливий

=== Правило на кілька сутностей: місткість складу ===
W-01 Центральний склад, місткість 200 шт
P-004 [SKU-004] Фарба водоемульсійна 10л — 76 шт
  перевищення місткості: InvalidOperationException — Не можна прийняти 10 шт: на складі W-01 зайнято 196 із 200
P-001 [SKU-001] Цемент М400 25кг — 120 шт
```

### Чим DTO відрізняється від сутності

`ProductDto` це формат даних: він переносить значення з файлу і в майбутньому у сховище, тому може містити будь-що, зокрема від'ємну кількість. `Product` захищає правила: його не можна створити в некоректному стані, а залишок змінюється лише через методи. Один тип замість двох не підходить, бо десеріалізатору потрібно вільно заповнювати поля, а сутність саме це забороняє. Зв'язок між ними: `ToDto` / `FromDto`. Журнал рухів у DTO не входить, тому після відновлення він порожній.

### Додаткові завдання

**1. Імпорт у сутності.** `ProductDomainMapper.ToDomain` бере `ImportResult<ProductDto>` і повертає сутності разом із переліком відхилених записів. Приклад `data/domain.csv`: порожній `id` та порожню одиницю виміру CSV-парсер пропускає, а домен відхиляє.

`dotnet run --project src/Cli -- data/domain.csv --domain`

```text
Створено сутностей: 2
  P-001 [SKU-001] Цемент М400 25кг — 120 шт
  P-004 [SKU-004] Фарба водоемульсійна 10л — 36 шт
Відхилено записів: 3
  ! рядок 6: кількість '-3' не є невід'ємним числом
  ! запис id='', sku='SKU-002': Ідентифікатор товару обов'язковий (Parameter 'id')
  ! запис id='P-003', sku='SKU-003': Одиниця виміру не може бути порожньою (Parameter 'unit')
Статистика: усього 5 / прийнято 2 / пропущено 3 / помилок 60.0%
```

**2. Правило на дві сутності.** `WarehouseService.Receive` не дає прийняти товар, якщо сумарний залишок перевищить місткість складу. Правило не належить жодній сутності: `Product` не знає про інші товари, а `Warehouse` їх не зберігає. Щоб перевірити правило, потрібен увесь список товарів складу, тому такі правила виносять у сервіс, який (з тижня 5) бере цей список зі сховища.

Обмеження поточної версії: прямий виклик `product.RegisterArrival` обходить перевірку місткості, а повноту списку `stored` забезпечує той, хто викликає сервіс. Склад вимірюється в одній одиниці, і `Warehouse` поки не має мапінгу в DTO.

**3. Явний стан.** `enum ProductStatus` і switch expression у `Product.ChangeStatus`:

| Із стану | Дозволено перейти |
|---|---|
| `Active` | `Blocked`, `Discontinued` (лише з нульовим залишком) |
| `Blocked` | `Active`, `Discontinued` (лише з нульовим залишком) |
| `Discontinued` | нікуди, це кінцевий стан |

```csharp
bool allowed = (Status, target) switch
{
    (ProductStatus.Active, ProductStatus.Blocked) => true,
    (ProductStatus.Blocked, ProductStatus.Active) => true,
    (ProductStatus.Active or ProductStatus.Blocked, ProductStatus.Discontinued) => true,
    _ => false
};
```

Стан зберігається в `ProductDto.Status` рядком; якщо поля немає (наприклад, у CSV), товар вважається активним.

## Звіт (лабораторна 5)

### Інтерфейс і його методи

`ICatalogStore` (`Core/Abstractions`) описує лише те, що потрібно сервісу:

| Метод | Навіщо |
|---|---|
| `IReadOnlyList<Product> List()` | показати всі записи; `IReadOnlyList`, щоб зовнішній код не міняв сховище в обхід `Add/Update/Remove` |
| `Product? GetById(string id)` | знайти запис; `null`, якщо його немає |
| `void Add(Product item)` | додати новий запис; дубль `id` відхиляється |
| `void Update(Product item)` | зберегти змінений запис (після `Receive`, `Issue`) |
| `bool Remove(string id)` | видалити; `false`, якщо такого запису не було |

У контракті немає `Save` чи `Flush`: це особливості файлу, і сервіс про них знати не повинен.

### Дві реалізації

| | `InMemoryCatalogStore` | `FileCatalogStore` |
|---|---|---|
| Де живуть дані | `Dictionary<string, Product>` | кеш у пам'яті + файл JSON |
| Початкові дані | через конструктор (`SampleData.Products()`) | з файлу, якщо він є (читається при першому зверненні) |
| Запис | лише в пам'ять | `Flush` після кожного `Add/Update/Remove` |
| Після завершення програми | дані зникають | дані лишаються |
| Формат | немає | масив `ProductDto` у JSON, `WriteIndented = true` |

Шлях до файлу: `Path.Combine(AppContext.BaseDirectory, "data", "catalog.json")`, тобто каталог `data` біля зібраної програми (`src/Cli/bin/Debug/net10.0/data/catalog.json`), а не корінь репозиторію. На диск іде `ProductDto`, а не сутність: `Product` має приватні сеттери та інваріанти, тому мапінг робить `product.ToDto()` і `Product.FromDto(dto)`. Журнал рухів у DTO не входить, тому після завантаження з файлу він порожній.

### Схема залежностей

```text
Cli (Program.cs)  →  CatalogService  →  ICatalogStore  ←  InMemoryCatalogStore
                                                      ←  FileCatalogStore
                                                      ←  CachingCatalogStore (обгортає будь-яке з двох)
```

`Core` не посилається на `Cli`. Сервіс бачить лише інтерфейс. Конкретні класи створює тільки `Program.cs` (і варіант з `StoreFactory` у тому ж проєкті Cli).

### Composition root (`src/Cli/Program.cs`)

```csharp
bool useFile = cliArgs.Contains("--file");
string dataPath = Path.Combine(AppContext.BaseDirectory, "data", "catalog.json");

ICatalogStore baseStore = useFile
    ? new FileCatalogStore(dataPath)
    : new InMemoryCatalogStore(SampleData.Products());
store = useCache ? new CachingCatalogStore(baseStore) : baseStore;

var service = new CatalogService(store);
```

Бібліотеку `Microsoft.Extensions.DependencyInjection` не підключено: контейнер з'явиться на тижні 10 разом з Api.

### Сервіс і сценарій

`CatalogService(ICatalogStore store)` має операції `Add`, `Receive`, `Issue`, `All`, `Find`, `Search`, `ReceiveWithCapacity`. `Receive` і `Issue` беруть товар зі сховища (`GetById`), викликають метод сутності з тижня 4 (він перевіряє інваріанти) і зберігають результат (`Update`). Якщо запису немає, кидається `InvalidOperationException("Немає запису з id=...")`.

Сценарій у `Program.cs`: додати товар, прийняти, видати, показати список, знайти за id, пошук за умовою. Потім відмови: дубль `id`, прийом на неіснуючий `id`, видача більша за залишок. Помилки перехоплює `TryDo` і друкує тип та повідомлення без stack trace.

<!-- LAB5_OUTPUT_START -->
Вивід `dotnet run --project src/Cli` (режим пам'яті; дані зникають після виходу). Фактичний вивід запуску на цьому Mac, id нового товару щоразу різний:

```text
Сховище: InMemoryCatalogStore

=== Сценарій 1: додати, прийняти, видати, знайти ===
Додано: 1c64fae5 [SKU-101] Кабель UTP cat6 — 50 м
Після приходу 25: 1c64fae5 [SKU-101] Кабель UTP cat6 — 75 м
Після видачі 10: 1c64fae5 [SKU-101] Кабель UTP cat6 — 65 м

=== Список (19) ===
  P-001    SKU-001    Цемент М400 25кг             120 шт
  P-002    SKU-002    Пісок будівельний             18 т
  P-003    SKU-003    Цегла червона               4200 шт
  P-004    SKU-004    Фарба водоемульсійна 10л      36 шт
  P-005    SKU-005    Шпаклівка фінішна            250 кг
  P-006    SKU-006    Кабель ВВГ 3x2.5             300 м
  P-007    SKU-007    Труба ПВХ 50мм               150 м
  P-008    SKU-008    Цвяхи 100мм                   40 кг
  P-009    SKU-009    Шурупи 4x40                   85 уп
  P-010    SKU-010    Плитка керамічна 30x30        96 м2
  P-011    SKU-011    Гіпсокартон 12.5мм            64 шт
  P-012    SKU-012    Клей для плитки 25кг          48 шт
  P-013    SKU-013    Ґрунтовка 5л                  22 шт
  P-014    SKU-014    Шпаклівка стартова 20кг       31 шт
  P-015    SKU-015    Перфоратор                     6 шт
  P-016    SKU-016    Кутова шліфмашина              9 шт
  P-017    SKU-017    Рукавиці робочі              200 пар
  P-018    SKU-018    Лампа LED 10Вт               150 шт
  1c64fae5 SKU-101    Кабель UTP cat6               65 м

=== Пошук за умовою (Func<Product, bool>): залишок менше 40 ===
  P-002 [SKU-002] Пісок будівельний — 18 т
  P-004 [SKU-004] Фарба водоемульсійна 10л — 36 шт
  P-013 [SKU-013] Ґрунтовка 5л — 22 шт
  P-014 [SKU-014] Шпаклівка стартова 20кг — 31 шт
  P-015 [SKU-015] Перфоратор — 6 шт
  P-016 [SKU-016] Кутова шліфмашина — 9 шт

=== Сценарій 2: відмови ===
  дубль id: InvalidOperationException — Запис з id=1c64fae5 уже існує.
  прийом на неіснуючий id: InvalidOperationException — Немає запису з id=NO-SUCH.
  видача більша за залишок: InvalidOperationException — Не можна видати 1000: залишок SKU-101 = 65

=== Місткість складу: список товарів сервіс бере зі сховища сам ===
W-01 Центральний склад, місткість 200 шт
P-004 [SKU-004] Фарба водоемульсійна 10л — 76 шт
  перевищення місткості: InvalidOperationException — Не можна прийняти 10 шт: на складі W-01 зайнято 196 із 200
P-001 [SKU-001] Цемент М400 25кг — 120 шт
```

Вивід `dotnet run --project src/Cli -- --file`, перший запуск (файлу ще не було, у ньому лише додані цим запуском записи):

```text
Сховище: FileCatalogStore
Файл даних: /Users/ustym/Desktop/labs/КПП/кпп(4)/CrossApp/src/Cli/bin/Debug/net10.0/data/catalog.json

=== Сценарій 1: додати, прийняти, видати, знайти ===
Додано: 2d9edb94 [SKU-101] Кабель UTP cat6 — 50 м
Після приходу 25: 2d9edb94 [SKU-101] Кабель UTP cat6 — 75 м
Після видачі 10: 2d9edb94 [SKU-101] Кабель UTP cat6 — 65 м

=== Список (1) ===
  2d9edb94 SKU-101    Кабель UTP cat6               65 м
```

Другий запуск з `--file`: файл `catalog.json` уже існує, попередній запис на місці, до нього додався новий:

```text
Сховище: FileCatalogStore
Файл даних: /Users/ustym/Desktop/labs/КПП/кпп(4)/CrossApp/src/Cli/bin/Debug/net10.0/data/catalog.json

=== Сценарій 1: додати, прийняти, видати, знайти ===
Додано: 718b4217 [SKU-101] Кабель UTP cat6 — 50 м
Після приходу 25: 718b4217 [SKU-101] Кабель UTP cat6 — 75 м
Після видачі 10: 718b4217 [SKU-101] Кабель UTP cat6 — 65 м

=== Список (2) ===
  2d9edb94 SKU-101    Кабель UTP cat6               65 м
  718b4217 SKU-101    Кабель UTP cat6               65 м
```

Фрагмент `catalog.json` (кирилиця екранована як `\uXXXX`, це штатна поведінка `System.Text.Json`):

```json
[
  {
    "Id": "2d9edb94",
    "Sku": "SKU-101",
    "Name": "\u041A\u0430\u0431\u0435\u043B\u044C UTP cat6",
    "Unit": "\u043C",
    "Quantity": 65,
    "Note": null,
    "Status": "Active"
  },
  ...
```

З `--cache` останній рядок виводу: `Кеш: звернень до внутрішнього сховища = 1`, тобто кеш під час усього сценарію один раз прочитав внутрішнє сховище.
<!-- LAB5_OUTPUT_END -->

### Що зміниться на тижні 11, коли з'явиться база даних

`CatalogService`, `Product` і `ProductDto` не змінюються. З'явиться новий клас сховища на Entity Framework Core (наприклад, `DbCatalogStore : ICatalogStore`) і замість шляху до файлу в `Program.cs` буде рядок підключення до БД. Єдине місце, яке зміниться, це вибір реалізації в composition root. Саме для цього контракт винесено в інтерфейс.

### Додаткові завдання лабораторної 5

1. **Декоратор `CachingCatalogStore`** приймає інше сховище в конструкторі й сам реалізує `ICatalogStore`. Читання він обслуговує з власного кешу, а запис передає внутрішньому сховищу. Властивість `InnerReads` показує, скільки разів кеш звертався до внутрішнього сховища (один раз, при першому читанні). Запуск: `-- --cache`. `FileCatalogStore` уже має власний кеш, тому над ним декоратор дублює кешування: вправа показує патерн, а справжня користь від нього буде над повільнішим сховищем.
2. **Пошук `Search(Func<Product, bool> predicate)`**: умову пошуку передає той, хто викликає (у демонстрації `x => x.Quantity < 40`). Це підготовка до LINQ на тижнях 6 і 7.
3. **`StoreFactory.Create(args)`** (`Cli/StoreFactory.cs`) робить той самий вибір, що й `Program.cs`. Запуск: `-- --factory`. Порівняння: з фабрикою `Program.cs` коротший, а вибір сховища можна перевикористати; без фабрики весь вибір видно в одному місці. Фабрика лежить у Cli, а не в Core, бо конкретні сховища мають створюватися лише в composition root.

### Зміни, які зроблено в зв'язку з відомими обмеженнями лабораторної 4

- Список товарів для перевірки місткості тепер бере сам сервіс зі сховища: `CatalogService.ReceiveWithCapacity` (раніше його передавав той, хто викликає `WarehouseService`).
- Сценарії лабораторної 4 тепер запускаються через `--lab4`, бо запуск без аргументів показує сценарій лабораторної 5.

### Обмеження

- `CatalogService.Receive` викликає `product.RegisterArrival` напряму і місткість складу не перевіряє; прихід з перевіркою місткості йде через `ReceiveWithCapacity`.
- `Update` у сховищах не перевіряє, що запис існує: сервіс вже перевірив це через `GetById`.
- Журнал рухів не зберігається у файлі (його немає в `ProductDto`).
- Кирилиця у `catalog.json` записується як `\uXXXX`: це штатне екранування `System.Text.Json`, налаштуємо на тижні 9.
- Склад вимірюється в одній одиниці виміру, `Warehouse` не має мапінгу в DTO.

