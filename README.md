# CrossApp

Наскрізний проєкт з крос-платформного програмування.

## Предметна область: Склад

Сутності: Product (товар), StockBatch (партія), Warehouse (склад), Movement (переміщення).

Призначення: облік залишків товарів по партіях.

## Запуск

```bash
dotnet build
dotnet run --project src/Cli
```

Додатково (вивід у форматі JSON):

```bash
dotnet run --project src/Cli -- --json
```

## Середовище

.NET SDK 10.0.401, macOS 27.0 (Apple M3), RID: osx-arm64, Visual Studio Code

## Звіт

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