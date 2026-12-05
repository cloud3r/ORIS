namespace DotAndGame.Server;

public class Program
{
    private const int DefaultPort = 8888;

    public static async Task Main(string[] args)
    {
        int port = args.Length > 0 && int.TryParse(args[0], out int p)
            ? p
            : DefaultPort;

        using var cts = new CancellationTokenSource();

        Console.CancelKeyPress += (_, e) =>
        {
            e.Cancel = true;
            cts.Cancel();
        };

        var server = new TcpGameServer(port);

        Console.WriteLine("DotAndGame server started.");
        Console.WriteLine($"Port: {port}");
        Console.WriteLine("Waiting for clients... (Ctrl+C to stop)");

        await server.RunAsync(cts.Token);

        Console.WriteLine("Server stopped.");
    }
}
