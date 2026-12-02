using System.Text.Json;

namespace CardSite.Configuration;

public sealed class ConfigurationManager
{
    private static ConfigurationManager? _instance;

    public ServerSettings Server { get; }

    private ConfigurationManager()
    {
        string settingsPath = Path.Combine(
            AppContext.BaseDirectory,
            "settings.json");

        if (!File.Exists(settingsPath))
        {
            throw new FileNotFoundException(
                "settings.json not found.",
                settingsPath);
        }

        string json = File.ReadAllText(settingsPath);

        Server = JsonSerializer.Deserialize<ServerSettings>(
            json,
            new JsonSerializerOptions
            {
                PropertyNameCaseInsensitive = true
            }) ?? throw new InvalidOperationException(
            "Failed to load server settings.");
    }

    public static ConfigurationManager GetInstance()
    {
        return _instance ??= new ConfigurationManager();
    }
}