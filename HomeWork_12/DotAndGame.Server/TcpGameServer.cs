using System.Net;
using System.Net.Sockets;
using DotAndGame.Shared;

namespace DotAndGame.Server;

public class TcpGameServer
{
    private readonly TcpListener _listener;
    private readonly GameState _state = new();
    
    private readonly object _sync = new();
    
    private readonly List<ClientHandler> _clients = new();

    public TcpGameServer(int port)
    {
        _listener = new TcpListener(IPAddress.Any, port);
    }

    public async Task RunAsync(CancellationToken cancellationToken = default)
    {
        _listener.Start();

        try
        {
            while (!cancellationToken.IsCancellationRequested)
            {
                TcpClient tcpClient =
                    await _listener.AcceptTcpClientAsync(cancellationToken);

                var handler = new ClientHandler(tcpClient, this);

                Console.WriteLine($"New connection: {tcpClient.Client.RemoteEndPoint}");

                _ = handler.RunAsync();
            }
        }
        catch (OperationCanceledException)
        {
        }
        finally
        {
            _listener.Stop();
        }
    }
    
    internal bool ProcessMessage(ClientHandler client, GameMessage message)
    {
        switch (message.Type)
        {
            case MessageTypes.Join:
                return HandleJoin(client, message);

            case MessageTypes.PlacePoint:
                return HandlePlacePoint(client, message);

            default:
                Console.WriteLine(
                    $"[{client.RemoteAddress}] Unknown message type '{message.Type}' ignored.");
                return true;
        }
    }

    private bool HandleJoin(ClientHandler client, GameMessage message)
    {
        string? name = GameState.NormalizeName(message.Name);

        if (name == null)
        {
            client.Enqueue(ErrorMessage("Имя игрока не может быть пустым."));
            return false;
        }

        lock (_sync)
        {
            if (client.Player != null)
                return true;

            Player player = _state.AddPlayer(name);
            client.Player = player;
            _clients.Add(client);
            
            GameSnapshot snapshot = _state.GetSnapshot();

            client.Enqueue(new GameMessage
            {
                Type = MessageTypes.GameState,
                PlayerId = player.Id,
                Players = snapshot.Players,
                Points = snapshot.Points
            }.ToJson());
            
            BroadcastLocked(
                new GameMessage
                {
                    Type = MessageTypes.Players,
                    Players = snapshot.Players
                }.ToJson(),
                excluded: client);

            Console.WriteLine(
                $"{player.Name} joined ({player.Color}). Players: {snapshot.Players.Count}");
        }

        return true;
    }

    private bool HandlePlacePoint(ClientHandler client, GameMessage message)
    {
        lock (_sync)
        {
            Player? player = client.Player;

            if (player == null)
            {
                client.Enqueue(ErrorMessage("Сначала необходимо выполнить Join."));
                return false;
            }

            GamePoint? point = _state.AddPoint(player.Id, message.X, message.Y);

            if (point == null)
                return true;

            BroadcastLocked(
                new GameMessage
                {
                    Type = MessageTypes.PointAdded,
                    PlayerId = point.PlayerId,
                    Color = point.Color,
                    X = point.X,
                    Y = point.Y
                }.ToJson());
        }

        return true;
    }

    internal void OnClientDisconnected(ClientHandler client)
    {
        lock (_sync)
        {
            if (!_clients.Remove(client) || client.Player == null)
                return;

            Player player = client.Player;
            
            _state.RemovePlayer(player.Id);

            Console.WriteLine(
                $"{player.Name} disconnected. Players: {_state.PlayerCount}");

            if (_state.PlayerCount == 0)
            {
                Console.WriteLine("Last player left. Game field cleared.");
                return;
            }

            BroadcastLocked(new GameMessage
            {
                Type = MessageTypes.Players,
                Players = _state.GetSnapshot().Players
            }.ToJson());
        }
    }
    
    private void BroadcastLocked(string json, ClientHandler? excluded = null)
    {
        foreach (ClientHandler client in _clients)
        {
            if (client != excluded)
                client.Enqueue(json);
        }
    }

    private static string ErrorMessage(string text) =>
        new GameMessage { Type = MessageTypes.Error, Error = text }.ToJson();
}
