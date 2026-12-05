using System.Collections.ObjectModel;
using DotAndGame.Graphics;
using DotAndGame.Models;
using DotAndGame.Services;
using DotAndGame.Shared;
using Microsoft.Maui.Graphics;

namespace DotAndGame;

public partial class MainPage : ContentPage
{
    private readonly TcpGameClient _client = new();

    private readonly GameFieldDrawable _gameField = new();

    private string? _currentPlayerId;

    // true после получения GameState, т.е. после того, как сервер принял Join.
    private bool _inGame;

    private string? _lastError;

    public ObservableCollection<PlayerItem> Players { get; } = new();

    public MainPage()
    {
        InitializeComponent();

        GameGraphicsView.Drawable = _gameField;
        PlayersCollectionView.ItemsSource = Players;

        _client.GameStateReceived += OnGameStateReceived;
        _client.PlayersUpdated += OnPlayersUpdated;
        _client.PointAdded += OnPointAdded;
        _client.ErrorReceived += OnErrorReceived;
        _client.Disconnected += OnDisconnected;
    }

    // ---------- Подключение / отключение ----------

    private async void OnConnectClicked(object? sender, EventArgs e)
    {
        string name = NameEntry.Text?.Trim() ?? "";

        if (string.IsNullOrWhiteSpace(name))
        {
            StatusLabel.Text = "Введите имя пользователя.";
            return;
        }

        ConnectButton.IsEnabled = false;
        StatusLabel.Text = "Подключение...";
        _lastError = null;

        try
        {
            // Игровой экран откроется, когда сервер пришлёт GameState.
            await _client.ConnectAsync(name);
        }
        catch (Exception ex)
        {
            _client.Disconnect();

            ShowConnectPanel("Не удалось подключиться.");

            await DisplayAlert("Ошибка подключения", ex.Message, "OK");
        }
    }

    private void OnDisconnectClicked(object? sender, EventArgs e)
    {
        _client.Disconnect();

        ShowConnectPanel("");
    }

    private void ShowConnectPanel(string message)
    {
        _inGame = false;
        _currentPlayerId = null;

        Players.Clear();
        _gameField.Points.Clear();
        GameGraphicsView.Invalidate();

        GamePanel.IsVisible = false;
        ConnectPanel.IsVisible = true;

        ConnectButton.IsEnabled = true;
        StatusLabel.Text = message;
    }

    // ---------- Сообщения сервера (приходят из фонового потока) ----------

    private void OnGameStateReceived(GameMessage message)
    {
        MainThread.BeginInvokeOnMainThread(() =>
        {
            _currentPlayerId = message.PlayerId;

            // Полностью заменяем локальное состояние состоянием сервера.
            ApplyPlayers(message.Players);

            _gameField.Points.Clear();
            _gameField.Points.AddRange(message.Points ?? []);

            _inGame = true;
            StatusLabel.Text = "";
            ConnectPanel.IsVisible = false;
            GamePanel.IsVisible = true;

            GameGraphicsView.Invalidate();
        });
    }

    private void OnPlayersUpdated(List<Player> players)
    {
        MainThread.BeginInvokeOnMainThread(() => ApplyPlayers(players));
    }

    private void OnPointAdded(GamePoint point)
    {
        MainThread.BeginInvokeOnMainThread(() =>
        {
            _gameField.Points.Add(point);

            GameGraphicsView.Invalidate();
        });
    }

    private void OnErrorReceived(string error)
    {
        MainThread.BeginInvokeOnMainThread(() =>
        {
            _lastError = error;
            StatusLabel.Text = error;
        });
    }

    private void OnDisconnected()
    {
        MainThread.BeginInvokeOnMainThread(() =>
        {
            string message = _lastError
                ?? (_inGame
                    ? "Соединение с сервером потеряно."
                    : "Сервер закрыл соединение.");

            _client.Disconnect();

            ShowConnectPanel(message);
        });
    }

    private void ApplyPlayers(List<Player>? players)
    {
        Players.Clear();

        foreach (Player player in players ?? [])
        {
            Players.Add(new PlayerItem(player, player.Id == _currentPlayerId));
        }
    }

    // ---------- Нажатие на игровое поле ----------

    private async void GameGraphicsView_StartInteraction(
        object? sender,
        TouchEventArgs e)
    {
        if (!_inGame || e.Touches.Length == 0)
            return;

        PointF touch = e.Touches[0];

        if (GameGraphicsView.Width <= 0 ||
            GameGraphicsView.Height <= 0)
        {
            return;
        }

        // Относительные координаты не зависят от размера поля на устройстве.
        float x = (float)(touch.X / GameGraphicsView.Width);
        float y = (float)(touch.Y / GameGraphicsView.Height);

        if (x < 0 || x > 1 || y < 0 || y > 1)
            return;

        try
        {
            // Точку на поле не добавляем: она появится, когда сервер
            // подтвердит её сообщением PointAdded.
            await _client.SendPointAsync(x, y);
        }
        catch (Exception ex) when (ex is IOException or ObjectDisposedException)
        {
            // Соединение потеряно — об этом сообщит событие Disconnected.
        }
    }
}
