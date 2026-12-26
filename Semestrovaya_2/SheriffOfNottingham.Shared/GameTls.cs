using System.Security.Authentication;

namespace Sheriff.Protocol;

public static class GameTls
{
    public const string ServiceName = "sheriff.invalid";
    public const SslProtocols Versions = SslProtocols.Tls12 | SslProtocols.Tls13;
    public static readonly TimeSpan Timeout = TimeSpan.FromSeconds(10);

    public static string FingerprintPath(int port) => Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
        "SheriffOfNottingham", $"server-{port}.sha256");
}
