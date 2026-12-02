using System.Net.Sockets;
using System.Text;

namespace DotAndGame.ClientConsole;

public class Program
{
    private const string ServerAddress = "127.0.0.1";
    private const int ServerPort = 8888;

    public static async Task Main()
    {
        Console.Write("Введите ваше имя: ");
        string? name = Console.ReadLine();

        if (string.IsNullOrWhiteSpace(name))
        {
            Console.WriteLine("Имя не может быть пустым.");
            return;
        }

        using var client = new TcpClient();

        try
        {
            await client.ConnectAsync(ServerAddress, ServerPort);

            Console.WriteLine("Подключение к серверу установлено.");

            using NetworkStream stream = client.GetStream();

            using var reader = new StreamReader(
                stream,
                Encoding.UTF8,
                false,
                1024,
                true);

            using var writer = new StreamWriter(
                stream,
                new UTF8Encoding(false),
                1024,
                true)
            {
                AutoFlush = true
            };

            await writer.WriteLineAsync(name.Trim());
            
            Task receiveTask = ReceiveMessagesAsync(reader);

            Console.WriteLine("Вы подключены к чату.");
            Console.WriteLine("Для выхода введите /exit.");

            while (client.Connected)
            {
                string? message = Console.ReadLine();

                if (message == null ||
                    message.Equals("/exit", StringComparison.OrdinalIgnoreCase))
                {
                    break;
                }

                if (string.IsNullOrWhiteSpace(message))
                    continue;

                await writer.WriteLineAsync(message);
            }

            client.Close();

            await receiveTask;

            Console.WriteLine("Вы отключились от сервера.");
        }
        catch (SocketException)
        {
            Console.WriteLine("Не удалось подключиться к серверу.");
            Console.WriteLine("Проверьте, запущен ли сервер.");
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
            string? message;

            while ((message = await reader.ReadLineAsync()) != null)
            {
                Console.WriteLine(message);
            }
        }
        catch (IOException)
        {
            Console.WriteLine("Соединение с сервером потеряно.");
        }
    }
}