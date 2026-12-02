using DotAndGame.Services;

namespace DotAndGame;

public partial class MainPage : ContentPage
{
    private readonly TcpChatClient _chatClient = new();

    public MainPage()
    {
        InitializeComponent();
    }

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

        var chatPage = new ChatPage(_chatClient);

        try
        {
            await _chatClient.ConnectAsync(name);

            StatusLabel.Text = "";

            await Navigation.PushAsync(chatPage);
        }
        catch (Exception ex)
        {
            _chatClient.Disconnect();

            ConnectButton.IsEnabled = true;
            StatusLabel.Text = "Не удалось подключиться.";

            await DisplayAlert(
                "Ошибка подключения",
                ex.Message,
                "OK");
        }
    }
}