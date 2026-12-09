using Core;
using Core.Abstractions;
using Core.Storage;

namespace Cli;

// Додаткове завдання: той самий вибір реалізації, що й у Program.cs, але в окремому класі.
// Фабрика лежить у Cli, а не в Core: конкретні сховища створюються лише в composition root.
internal static class StoreFactory
{
    public static ICatalogStore Create(string[] args)
    {
        ArgumentNullException.ThrowIfNull(args);

        bool useFile = args.Contains("--file");
        bool useCache = args.Contains("--cache");
        string dataPath = Path.Combine(AppContext.BaseDirectory, "data", "catalog.json");

        ICatalogStore store = useFile
            ? new FileCatalogStore(dataPath)
            : new InMemoryCatalogStore(SampleData.Products());
        return useCache ? new CachingCatalogStore(store) : store;
    }
}
