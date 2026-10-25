using System.Runtime.InteropServices;

namespace Core;

/// <summary>
/// Результат вимірювання середовища виконання. Лише зберігає значення,
/// нічого не друкує: друк (форматування) — робота Cli.
/// </summary>
public sealed record EnvironmentReport(
    string OsDescription,
    string FrameworkDescription,
    string ProcessArchitecture,
    string DetectedRid,
    string ReportedRid,
    string BaseDirectory,
    string BuildNote);

/// <summary>
/// Збирає інформацію про середовище. Це алгоритм, а не набір полів,
/// тому клас статичний, а дані повертаються в record.
/// </summary>
public static class EnvironmentInfo
{
    // Умовна компіляція: цей рядок відрізняється для net8.0 і net10.0.
#if NET10_0_OR_GREATER
    private const string BuildNote = "збірка під net10.0";
#else
    private const string BuildNote = "збірка під net8.0";
#endif

    public static EnvironmentReport Collect() => new(
        RuntimeInformation.OSDescription,
        RuntimeInformation.FrameworkDescription,
        RuntimeInformation.ProcessArchitecture.ToString(),
        DetectRid(),
        RuntimeInformation.RuntimeIdentifier,
        AppContext.BaseDirectory,
        BuildNote);

    // Ручне визначення RID: показує, з чого складається рядок на кшталт osx-arm64.
    private static string DetectRid()
    {
        string os =
            RuntimeInformation.IsOSPlatform(OSPlatform.Windows) ? "win" :
            RuntimeInformation.IsOSPlatform(OSPlatform.Linux) ? "linux" :
            RuntimeInformation.IsOSPlatform(OSPlatform.OSX) ? "osx" : "unknown";

        string arch = RuntimeInformation.ProcessArchitecture switch
        {
            Architecture.X64 => "x64",
            Architecture.X86 => "x86",
            Architecture.Arm64 => "arm64",
            Architecture.Arm => "arm",
            _ => "unknown"
        };

        return $"{os}-{arch}";
    }
}
