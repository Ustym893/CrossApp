using System.Text.Encodings.Web;
using System.Text.Json;
using Core;

Console.OutputEncoding = System.Text.Encoding.UTF8;

// Уся інформація про середовище збирається в Core. Тут лише виклик і форматування.
EnvironmentReport report = EnvironmentInfo.Collect();

if (args.Contains("--json"))
{
    var options = new JsonSerializerOptions
    {
        Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping // читабельна кирилиця
    };

    Console.WriteLine(JsonSerializer.Serialize(report, options)); // один рядок
    return;
}

Console.WriteLine("CrossApp – інформація про середовище");
Console.WriteLine(new string('-', 52));
Console.WriteLine($"ОС              : {report.OsDescription}");
Console.WriteLine($"Runtime         : {report.FrameworkDescription}");
Console.WriteLine($"Архітектура     : {report.ProcessArchitecture}");
Console.WriteLine($"RID (визначено) : {report.DetectedRid}");
Console.WriteLine($"RID (від .NET)  : {report.ReportedRid}");
Console.WriteLine($"Збірка Core     : {report.BuildNote}");
Console.WriteLine($"Каталог         : {report.BaseDirectory}");
