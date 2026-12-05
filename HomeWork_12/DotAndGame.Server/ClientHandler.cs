using System.Net.Sockets;
using System.Text;
using System.Threading.Channels;
using DotAndGame.Shared;

namespace DotAndGame.Server;

public class ClientHandler
{
    private readonly TcpClient _tcpClient;
    private readonly TcpGameServer _server;

    private readonly Channel<string> _outgoing =
        Channel.CreateUnbounded<string>(new UnboundedChannelOptions
        {
            SingleReader = true
        });

    public ClientHandler(TcpClient tcpClient, TcpGameServer server)
    {
        _tcpClient = tcpClient;
        _server = server;
    }


    public Player? Player { get; set; }

    public string RemoteAddress { get; private set; } = "unknown";
    
    public void Enqueue(string json) => _outgoing.Writer.TryWrite(json);

    public async Task RunAsync()
    {
        try
        {
            RemoteAddress = _tcpClient.Client.RemoteEndPoint?.ToString() ?? "unknown";
        }
        catch (ObjectDisposedException)
        {
            return;
        }

        Task writerTask = Task.CompletedTask;

        try
        {
            using (_tcpClient)
            {
                _tcpClient.NoDelay = true;

                NetworkStream stream = _tcpClient.GetStream();

                using var reader = new StreamReader(
                    stream, Encoding.UTF8, false, 1024, true);

                using var writer = new StreamWriter(
                    stream, new UTF8Encoding(false), 1024, true)
                {
                    AutoFlush = true
                };

                writerTask = WriteLoopAsync(writer);

                try
                {
                    string? line;

                    while ((line = await reader.ReadLineAsync()) != null)
                    {
                        if (string.IsNullOrWhiteSpace(line))
                            continue;

                        GameMessage? message = GameMessage.FromJson(line);

                        if (message == null)
                        {
                            Console.WriteLine($"[{RemoteAddress}] Invalid message ignored.");
                            continue;
                        }

                        if (!_server.ProcessMessage(this, message))
                            break;
                    }
                }
                catch (IOException)
                {
                    // соединение потеряно
                }
                catch (SocketException)
                {
                    // соединение потеряно
                }
                catch (ObjectDisposedException)
                {
                    // соединение закрыто
                }
                finally
                {
                    _server.OnClientDisconnected(this);

                    _outgoing.Writer.TryComplete();
                    
                    await Task.WhenAny(writerTask, Task.Delay(TimeSpan.FromSeconds(2)));
                }
            }
        }
        catch (Exception ex)
        {
            Console.WriteLine($"[{RemoteAddress}] Client error: {ex.Message}");
        }
    }

    private async Task WriteLoopAsync(StreamWriter writer)
    {
        try
        {
            await foreach (string json in _outgoing.Reader.ReadAllAsync())
            {
                await writer.WriteLineAsync(json);
            }
        }
        catch (IOException)
        {
            _tcpClient.Close();
        }
        catch (ObjectDisposedException)
        {
        }
    }
}
