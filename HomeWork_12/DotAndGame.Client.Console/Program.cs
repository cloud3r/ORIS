using System.Globalization;
using System.Net.Sockets;
using System.Text;
using DotAndGame.Shared;

namespace DotAndGame.ClientConsole;

public class Program
{
    public static async Task Main(string[] args)
    {
        string? name = args.Length > 0 ? args[0] : null;
        string host = args.Length > 1 ? args[1] : "127.0.0.1";
        int port = args.Length > 2 && int.TryParse(args[2], out int p) ? p : 8888;

        if (string.IsNullOrWhiteSpace(name))
        {
            Console.Write("Введите ваше имя: ");
            name = Console.ReadLine();
        }

        if (string.IsNullOrWhiteSpace(name))
        {
            Console.WriteLine("Имя не может быть пустым.");
            return;
        }

        using var client = new TcpClient();

        try
        {
            await client.ConnectAsync(host, port);

            using NetworkStream stream = client.GetStream();

            using var reader = new StreamReader(stream, Encoding.UTF8, false, 1024, true);

            using var writer = new StreamWriter(stream, new UTF8Encoding(false), 1024, true)
            {
                AutoFlush = true
            };

            await writer.WriteLineAsync(new GameMessage
            {
                Type = MessageTypes.Join,
                Name = name.Trim()
            }.ToJson());

            Task receiveTask = ReceiveMessagesAsync(reader);

            Console.WriteLine("Подключено. Введите 'x y' (например 0.25 0.4) чтобы поставить точку, /exit для выхода.");

            while (client.Connected && !receiveTask.IsCompleted)
            {
                string? input = Console.ReadLine();

                if (input == null ||
                    input.Equals("/exit", StringComparison.OrdinalIgnoreCase))
                {
                    break;
                }

                string[] parts = input.Split(' ', StringSplitOptions.RemoveEmptyEntries);

                if (parts.Length == 2 &&
                    float.TryParse(parts[0], NumberStyles.Float, CultureInfo.InvariantCulture, out float x) &&
                    float.TryParse(parts[1], NumberStyles.Float, CultureInfo.InvariantCulture, out float y))
                {
                    await writer.WriteLineAsync(new GameMessage
                    {
                        Type = MessageTypes.PlacePoint,
                        X = x,
                        Y = y
                    }.ToJson());
                }
                else if (!string.IsNullOrWhiteSpace(input))
                {
                    Console.WriteLine("Неверная команда. Формат: x y");
                }
            }

            client.Close();

            await receiveTask;

            Console.WriteLine("Вы отключились от сервера.");
        }
        catch (SocketException)
        {
            Console.WriteLine("Не удалось подключиться к серверу. Проверьте, запущен ли сервер.");
        }
        catch (IOException ex)
        {
            Console.WriteLine($"Ошибка соединения: {ex.Message}");
        }
    }

    private static async Task ReceiveMessagesAsync(StreamReader reader)
    {
        try
        {
            string? line;

            while ((line = await reader.ReadLineAsync()) != null)
            {
                GameMessage? message = GameMessage.FromJson(line);

                if (message == null)
                    continue;

                switch (message.Type)
                {
                    case MessageTypes.GameState:
                        Console.WriteLine(
                            $"GameState: you={message.PlayerId}; players=[{FormatPlayers(message.Players)}]; points={message.Points?.Count ?? 0}");

                        foreach (GamePoint point in message.Points ?? [])
                            Console.WriteLine($"  point ({point.X:0.00}; {point.Y:0.00}) {point.Color} owner={point.PlayerId}");
                        break;

                    case MessageTypes.Players:
                        Console.WriteLine($"Players: [{FormatPlayers(message.Players)}]");
                        break;

                    case MessageTypes.PointAdded:
                        Console.WriteLine(
                            $"PointAdded: ({message.X:0.00}; {message.Y:0.00}) {message.Color} owner={message.PlayerId}");
                        break;

                    case MessageTypes.Error:
                        Console.WriteLine($"Error: {message.Error}");
                        break;
                }
            }
        }
        catch (IOException)
        {
        }
        catch (ObjectDisposedException)
        {
        }

        Console.WriteLine("Соединение с сервером закрыто.");
    }

    private static string FormatPlayers(List<Player>? players) =>
        string.Join(", ", (players ?? []).Select(pl => $"{pl.Name} {pl.Color}"));
}
