using System.Net.Sockets;
using System.Text;

namespace DotAndGame.Services;

public class TcpChatClient
{
    private TcpClient? _client;
    private StreamReader? _reader;
    private StreamWriter? _writer;
    private CancellationTokenSource? _cancellationTokenSource;

    private readonly SemaphoreSlim _sendLock = new(1, 1);

    public event Action<string>? MessageReceived;
    public event Action? Disconnected;

    public bool IsConnected => _client?.Connected == true;

    public async Task ConnectAsync(string name)
    {
        if (IsConnected)
            return;

        _client = new TcpClient();

        await _client.ConnectAsync("127.0.0.1", 8888);

        NetworkStream stream = _client.GetStream();

        _reader = new StreamReader(
            stream,
            Encoding.UTF8,
            false,
            1024,
            true);

        _writer = new StreamWriter(
            stream,
            new UTF8Encoding(false),
            1024,
            true)
        {
            AutoFlush = true
        };

        await _writer.WriteLineAsync(name);

        _cancellationTokenSource = new CancellationTokenSource();

        _ = ReceiveMessagesAsync(_cancellationTokenSource.Token);
    }

    public async Task SendMessageAsync(string message)
    {
        if (_writer == null || !IsConnected)
            return;

        await _sendLock.WaitAsync();

        try
        {
            await _writer.WriteLineAsync(message);
        }
        finally
        {
            _sendLock.Release();
        }
    }

    private async Task ReceiveMessagesAsync(CancellationToken cancellationToken)
    {
        try
        {
            while (!cancellationToken.IsCancellationRequested)
            {
                string? message = await _reader!.ReadLineAsync(
                    cancellationToken);

                if (message == null)
                    break;

                MessageReceived?.Invoke(message);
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
            Disconnected?.Invoke();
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
    }
}