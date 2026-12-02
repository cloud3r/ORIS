using System.Collections.ObjectModel;
using DotAndGame.Services;

namespace DotAndGame;

public partial class ChatPage : ContentPage
{
    private readonly TcpChatClient _chatClient;

    private readonly ObservableCollection<string> _messages = new();

    private bool _isLeaving;

    public ChatPage(TcpChatClient chatClient)
    {
        InitializeComponent();

        _chatClient = chatClient;

        MessagesList.ItemsSource = _messages;

        _chatClient.MessageReceived += OnMessageReceived;
        _chatClient.Disconnected += OnDisconnected;
    }

    private async void OnSendClicked(object? sender, EventArgs e)
    {
        string message = MessageEntry.Text?.Trim() ?? "";

        if (string.IsNullOrWhiteSpace(message))
            return;

        try
        {
            await _chatClient.SendMessageAsync(message);

            MessageEntry.Text = "";
        }
        catch (Exception ex)
        {
            await DisplayAlert("Ошибка", ex.Message, "OK");
        }
    }

    private void OnMessageReceived(string message)
    {
        MainThread.BeginInvokeOnMainThread(() =>
        {
            AddMessage(message);
        });
    }

    private void OnDisconnected()
    {
        MainThread.BeginInvokeOnMainThread(() =>
        {
            if (_isLeaving)
                return;

            StatusLabel.Text = "Соединение потеряно";
            StatusLabel.TextColor = Colors.Red;

            MessageEntry.IsEnabled = false;
            SendButton.IsEnabled = false;

            AddMessage("Соединение с сервером завершено.");
        });
    }

    private void AddMessage(string message)
    {
        _messages.Add(message);

        MessagesList.ScrollTo(
            _messages.Count - 1,
            position: ScrollToPosition.End,
            animate: true);
    }

    private async void OnDisconnectClicked(object? sender, EventArgs e)
    {
        _isLeaving = true;

        _chatClient.Disconnect();

        await Navigation.PopAsync();
    }

    protected override void OnDisappearing()
    {
        base.OnDisappearing();

        _chatClient.MessageReceived -= OnMessageReceived;
        _chatClient.Disconnected -= OnDisconnected;

        if (!_isLeaving)
        {
            _isLeaving = true;
            _chatClient.Disconnect();
        }
    }
}