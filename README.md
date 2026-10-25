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
  src/
    Core/
      Core.csproj           class library, net8.0;net10.0 (multi-targeting)
      EnvironmentInfo.cs    EnvironmentInfo.Collect() і record EnvironmentReport
    Cli/
      Cli.csproj            консольний застосунок, ProjectReference на Core
      Program.cs            лише виклик Core і форматування виводу
```

Залежність лише в один бік: **Cli → Core**. Core не посилається на Cli, інакше виникла б циклічна залежність, а незалежний Core можна буде підключити до Api та Blazor-клієнта.

Правило проєкту: жодної бізнес-логіки в `Program.cs`. Якщо рядок коду можна використати повторно в Api або Blazor, він належить Core.

### Домовленість про каталоги в Core на весь семестр

- `Core/Dto/` — record-типи формату даних (тиждень 3), наприклад `ProductDto`.
- `Core/Domain/` — сутності з поведінкою та інваріантами (тиждень 4).
- `Core/Storage/` — реалізації сховищ (тиждень 5).

Порожній каталог git не зберігає, тому кожен каталог створюється разом з першим типом (або з файлом-заглушкою `.gitkeep`).

## Запуск

```bash
dotnet build                              # збірка всього solution
dotnet build src/Core/Core.csproj         # збірка лише Core
dotnet run --project src/Cli              # запуск застосунку
dotnet run --project src/Cli -- --json    # вивід одним JSON-рядком
```

Core — це class library: точки входу немає, тому `dotnet run --project src/Core` не працює і це не помилка коду.

## Публікація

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
