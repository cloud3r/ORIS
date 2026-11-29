using System.Text.Json;

namespace CustomHttpServer.Framework.Configuration;

public sealed class ConfigurationManager
{
    private static ConfigurationManager? _instance;

    public ServerSettings Server { get; }
    public SecretSettings Secrets { get; }

    private ConfigurationManager()
    {
        var options = new JsonSerializerOptions
        {
            PropertyNameCaseInsensitive = true
        };

        string settingsPath = Path.Combine(
            AppContext.BaseDirectory,
            "settings.json");

        if (!File.Exists(settingsPath))
        {
            throw new FileNotFoundException(
                "Не найден settings.json.");
        }

        Server = JsonSerializer.Deserialize<ServerSettings>(
            File.ReadAllText(settingsPath),
            options
        ) ?? throw new InvalidOperationException(
            "Не удалось прочитать settings.json.");

        string connectionString =
            Environment.GetEnvironmentVariable(
                "HOMEWORK10_CONNECTION_STRING") ?? string.Empty;

        if (string.IsNullOrWhiteSpace(connectionString))
        {
            throw new InvalidOperationException(
                "Не задана переменная окружения HOMEWORK10_CONNECTION_STRING.");
        }

        Secrets = new SecretSettings
        {
            ConnectionString = connectionString
        };
    }

    public static ConfigurationManager GetInstance()
    {
        _instance ??= new ConfigurationManager();
        return _instance;
    }
}