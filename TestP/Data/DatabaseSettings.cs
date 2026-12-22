using System.IO;
using System.Text.Json;

namespace TestP.Data;

/// <summary>Настройки подключения, читаются из appsettings.json рядом с exe.</summary>
public sealed class DatabaseSettings
{
    private const string DefaultConnectionString =
        "Server=(localdb)\\MSSQLLocalDB;Database=TestP;Integrated Security=True;TrustServerCertificate=True";

    public string ConnectionString { get; init; } = DefaultConnectionString;
    public string ApplicationName { get; init; } = "TestP — Тестовые планы";
    public string DefaultTheme { get; init; } = "Light";

    public static DatabaseSettings Load()
    {
        var path = Path.Combine(AppContext.BaseDirectory, "appsettings.json");
        if (!File.Exists(path))
            return new DatabaseSettings();

        try
        {
            using var document = JsonDocument.Parse(File.ReadAllText(path));
            var root = document.RootElement;

            string? connectionString = null;
            string? appName = null;
            string? theme = null;

            if (root.TryGetProperty("ConnectionStrings", out var connections) &&
                connections.TryGetProperty("TestP", out var testP) &&
                testP.ValueKind == JsonValueKind.String)
            {
                connectionString = testP.GetString();
            }

            if (root.TryGetProperty("AppSettings", out var app))
            {
                appName = GetString(app, "ApplicationName");
                theme = GetString(app, "DefaultTheme");
            }

            return new DatabaseSettings
            {
                ConnectionString = string.IsNullOrWhiteSpace(connectionString) ? DefaultConnectionString : connectionString!,
                ApplicationName = appName ?? "TestP — Тестовые планы",
                DefaultTheme = theme ?? "Light"
            };
        }
        catch (JsonException)
        {
            return new DatabaseSettings();
        }
    }

    private static string? GetString(JsonElement element, string name) =>
        element.TryGetProperty(name, out var value) && value.ValueKind == JsonValueKind.String
            ? value.GetString()
            : null;
}
