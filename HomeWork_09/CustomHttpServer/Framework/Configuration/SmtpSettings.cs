namespace CustomHttpServer.Framework.Configuration;

public class SmtpSettings
{
    public string Host { get; set; } = "";
    public int Port { get; set; }
    public string User { get; set; } = "";
    public string Pass { get; set; } = "";

    public static SmtpSettings Load()
    {
        var settings = new SmtpSettings
        {
            Host = Environment.GetEnvironmentVariable(
                "HOMEWORK9_SMTP_HOST") ?? "",

            Port = int.TryParse(
                Environment.GetEnvironmentVariable(
                    "HOMEWORK9_SMTP_PORT"),
                out int port) ? port : 0,

            User = Environment.GetEnvironmentVariable(
                "HOMEWORK9_SMTP_USER") ?? "",

            Pass = Environment.GetEnvironmentVariable(
                "HOMEWORK9_SMTP_PASS") ?? ""
        };

        if (string.IsNullOrWhiteSpace(settings.Host))
            throw new InvalidOperationException(
                "Не задан HOMEWORK9_SMTP_HOST.");

        if (settings.Port <= 0 || settings.Port > 65535)
            throw new InvalidOperationException(
                "Некорректный HOMEWORK9_SMTP_PORT.");

        if (string.IsNullOrWhiteSpace(settings.User))
            throw new InvalidOperationException(
                "Не задан HOMEWORK9_SMTP_USER.");

        if (string.IsNullOrWhiteSpace(settings.Pass))
            throw new InvalidOperationException(
                "Не задан HOMEWORK9_SMTP_PASS.");

        return settings;
    }
}