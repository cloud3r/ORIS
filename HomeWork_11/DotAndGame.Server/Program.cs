using System.Collections.Concurrent;
using System.Net;
using System.Net.Sockets;
using System.Text;

namespace DotAndGame.Server;

public class Program
{
    private const int Port = 8888;

    private static readonly TcpListener Listener =
        new(IPAddress.Any, Port);

    private static readonly ConcurrentDictionary<TcpClient, ClientConnection>
        Clients = new();

    public static async Task Main()
    {
        Listener.Start();

        Console.WriteLine("DotAndGame server started.");
        Console.WriteLine($"Port: {Port}");
        Console.WriteLine("Waiting for clients...");

        try
        {
            while (true)
            {
                TcpClient tcpClient = await Listener.AcceptTcpClientAsync();

                Console.WriteLine(
                    $"New connection: {tcpClient.Client.RemoteEndPoint}");

                _ = HandleClientAsync(tcpClient);
            }
        }
        catch (SocketException)
        {
            Console.WriteLine("Server stopped.");
        }
        finally
        {
            Listener.Stop();
        }
    }

    private static async Task HandleClientAsync(TcpClient tcpClient)
    {
        ClientConnection? connection = null;

        try
        {
            using (tcpClient)
            {
                NetworkStream stream = tcpClient.GetStream();

                using var reader = new StreamReader(
                    stream,
                    Encoding.UTF8,
                    false,
                    1024,
                    true);

                using var writer = new StreamWriter(
                    stream,
                    new UTF8Encoding(false))
                {
                    AutoFlush = true
                };
                
                string? name = await reader.ReadLineAsync();

                if (string.IsNullOrWhiteSpace(name))
                {
                    await writer.WriteLineAsync(
                        "SERVER: Invalid username.");

                    return;
                }

                name = name.Trim();

                connection = new ClientConnection(name, writer);

                Clients.TryAdd(tcpClient, connection);

                Console.WriteLine($"{name} connected.");

                await BroadcastAsync(
                    $"SERVER: {name} joined the chat.");
                
                string? message;

                while ((message = await reader.ReadLineAsync()) != null)
                {
                    if (string.IsNullOrWhiteSpace(message))
                        continue;

                    string formattedMessage = $"{name}: {message}";

                    Console.WriteLine(formattedMessage);
                    
                    await BroadcastAsync(formattedMessage, tcpClient);
                }
            }
        }
        catch (IOException)
        {
            Console.WriteLine("Client connection lost.");
        }
        catch (SocketException ex)
        {
            Console.WriteLine($"Socket error: {ex.Message}");
        }
        catch (Exception ex)
        {
            Console.WriteLine($"Client error: {ex.Message}");
        }
        finally
        {
            if (connection != null)
            {
                Clients.TryRemove(tcpClient, out _);

                Console.WriteLine(
                    $"{connection.Name} disconnected.");

                await BroadcastAsync(
                    $"SERVER: {connection.Name} left the chat.");
            }
        }
    }

    private static async Task BroadcastAsync(
        string message,
        TcpClient? excludedClient = null)
    {
        ClientConnection[] clients = Clients
            .Where(pair => pair.Key != excludedClient)
            .Select(pair => pair.Value)
            .ToArray();

        await Task.WhenAll(
            clients.Select(client => client.SendAsync(message)));
    }
}

public class ClientConnection
{
    private readonly StreamWriter _writer;
    private readonly SemaphoreSlim _writeLock = new(1, 1);

    public string Name { get; }

    public ClientConnection(string name, StreamWriter writer)
    {
        Name = name;
        _writer = writer;
    }

    public async Task SendAsync(string message)
    {
        await _writeLock.WaitAsync();

        try
        {
            await _writer.WriteLineAsync(message);
            await _writer.FlushAsync();
        }
        catch (IOException)
        {
        }
        finally
        {
            _writeLock.Release();
        }
    }
}