using System.Net.Sockets;
using System.Text;
using DotAndGame.Shared;

namespace DotAndGame.Services;

public class TcpGameClient
{
    private const string ServerAddress = "127.0.0.1";
    private const int ServerPort = 8888;

    private TcpClient? _client;
    private StreamReader? _reader;
    private StreamWriter? _writer;
    private CancellationTokenSource? _cancellationTokenSource;

    private readonly SemaphoreSlim _sendLock = new(1, 1);
    
    public event Action<GameMessage>? GameStateReceived;
    
    public event Action<List<Player>>? PlayersUpdated;
    
    public event Action<GamePoint>? PointAdded;
    
    public event Action<string>? ErrorReceived;
    
    public event Action? Disconnected;

    public bool IsConnected => _client?.Connected == true;

    public async Task ConnectAsync(string name)
    {
        if (IsConnected)
            return;

        var client = new TcpClient { NoDelay = true };

        try
        {
            using var timeout = new CancellationTokenSource(TimeSpan.FromSeconds(5));

            await client.ConnectAsync(ServerAddress, ServerPort, timeout.Token);

            NetworkStream stream = client.GetStream();

            var reader = new StreamReader(stream, Encoding.UTF8, false, 1024, true);

            var writer = new StreamWriter(stream, new UTF8Encoding(false), 1024, true)
            {
                AutoFlush = true
            };

            _client = client;
            _reader = reader;
            _writer = writer;
            _cancellationTokenSource = new CancellationTokenSource();
            
            await SendAsync(new GameMessage
            {
                Type = MessageTypes.Join,
                Name = name
            });

            _ = ReceiveMessagesAsync(reader, _cancellationTokenSource.Token);
        }
        catch
        {
            Disconnect();
            client.Dispose();
            throw;
        }
    }
    
    public Task SendPointAsync(float x, float y)
    {
        return SendAsync(new GameMessage
        {
            Type = MessageTypes.PlacePoint,
            X = x,
            Y = y
        });
    }

    private async Task SendAsync(GameMessage message)
    {
        StreamWriter? writer = _writer;

        if (writer == null || !IsConnected)
            return;

        await _sendLock.WaitAsync();

        try
        {
            await writer.WriteLineAsync(message.ToJson());
        }
        finally
        {
            _sendLock.Release();
        }
    }

    private async Task ReceiveMessagesAsync(
        StreamReader reader,
        CancellationToken cancellationToken)
    {
        try
        {
            while (!cancellationToken.IsCancellationRequested)
            {
                string? line = await reader.ReadLineAsync(cancellationToken);

                if (line == null)
                    break;

                GameMessage? message = GameMessage.FromJson(line);

                if (message == null || cancellationToken.IsCancellationRequested)
                    continue;

                Dispatch(message);
            }
        }
        catch (IOException)
        {
        }
        catch (ObjectDisposedException)
        {
        }
        catch (OperationCanceledException)
        {
        }
        finally
        {
            if (!cancellationToken.IsCancellationRequested)
                Disconnected?.Invoke();
        }
    }

    private void Dispatch(GameMessage message)
    {
        switch (message.Type)
        {
            case MessageTypes.GameState:
                GameStateReceived?.Invoke(message);
                break;

            case MessageTypes.Players:
                PlayersUpdated?.Invoke(message.Players ?? []);
                break;

            case MessageTypes.PointAdded:
                PointAdded?.Invoke(new GamePoint
                {
                    X = message.X,
                    Y = message.Y,
                    PlayerId = message.PlayerId ?? string.Empty,
                    Color = message.Color ?? string.Empty
                });
                break;

            case MessageTypes.Error:
                ErrorReceived?.Invoke(message.Error ?? "Ошибка сервера.");
                break;
        }
    }

    public void Disconnect()
    {
        _cancellationTokenSource?.Cancel();
        _client?.Close();

        _reader?.Dispose();
        _writer?.Dispose();

        _client = null;
        _reader = null;
        _writer = null;
        _cancellationTokenSource = null;
    }
}
