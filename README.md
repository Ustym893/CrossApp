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
  src/
    Core/
      Core.csproj             class library, net8.0;net10.0
      EnvironmentInfo.cs      інформація про середовище (лабораторна 2)
      Dto/
        ProductDto.cs         record товару
        WarehouseDto.cs       record складу (додаткове завдання)
        ImportResult.cs       ImportResult<T>(Items, Errors)
        ImportStats.cs        статистика імпорту одним рядком (додаткове завдання)
        CatalogImportResult.cs
      Import/
        ProductCsvImporter.cs   Load(path) і приватний ParseLine: розбір рядка через switch
        ProductJsonImporter.cs  той самий результат із JSON (додаткове завдання)
        CatalogCsvImporter.cs   файл із префіксами P/W (додаткове завдання)
    Cli/
      Cli.csproj              консольний застосунок, ProjectReference на Core
      Program.cs              аргументи, виклик імпорту, вивід
```

Залежність лише в один бік: **Cli → Core**. Правило проєкту: жодної бізнес-логіки в `Program.cs`. Розбір рядка файлу живе в `Core/Import`, бо його використовуватимуть сховище (тиждень 5), LINQ-звіти (тиждень 7) і тести (тиждень 8).

### Домовленості

- Namespace: `Core`, `Core.Dto`, `Core.Import`. Скрізь file-scoped namespace (`namespace Core.Dto;`).
- `Core/Dto/` — record-типи формату даних (цей тиждень). З тижня 5 вони стануть форматом зберігання.
- `Core/Domain/` — сутності з поведінкою та інваріантами (тиждень 4).
- `Core/Storage/` — реалізації сховищ (тиждень 5).
- Порожній каталог git не зберігає, тому кожен каталог створюється разом з першим типом.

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
dotnet run --project src/Cli                           # імпорт data/sample.csv
dotnet run --project src/Cli -- data/valid.csv         # лише коректні рядки
dotnet run --project src/Cli -- data/sample.json       # імпортер обирається за розширенням (.csv / .json)
dotnet run --project src/Cli -- data/mixed.csv --catalog   # файл із рядками P і W
dotnet run --project src/Cli -- data/nope.csv ; echo $?    # неіснуючий файл: повідомлення і код 1
```

Код завершення: `0` — імпорт виконано (навіть якщо частину рядків пропущено), `1` — файл не знайдено, `2` — непідтримуване розширення або файл не вдалося прочитати.

Вивід для `data/sample.csv` (кількість записів, перші 5, пропущені рядки з номерами, статистика; фактичний вивід запуску на цьому Mac):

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

## Звіт (лабораторна 1)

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
