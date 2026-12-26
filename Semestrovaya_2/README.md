# Шериф Ноттингема

Сетевая карточная игра на 4 игроков: C#, .NET 10, клиент на .NET MAUI.

## Структура

| Папка | Назначение |
|---|---|
| `SheriffOfNottingham.Server` | Консольный сервер: состояние и правила игры |
| `SheriffOfNottingham.Client` | Клиент с графическим интерфейсом |
| `SheriffOfNottingham.Shared` | Общий код: протокол, состояние игры, настройки TLS |
| `SheriffOfNottingham.GameChecks` | Проверки игры по сети без интерфейса |

## Запуск (Windows)

```powershell
dotnet run --project SheriffOfNottingham.Server
dotnet build SheriffOfNottingham.Client -f net10.0-windows10.0.19041.0
```

Запустите 4 копии `SheriffOfNottingham.Client.exe` из папки `SheriffOfNottingham.Client\bin\Debug\net10.0-windows10.0.19041.0\win-x64`.

- На одном компьютере: адрес `127.0.0.1`, порт `8888`, поле отпечатка пустое.
- С другого компьютера: IP сервера и отпечаток SHA-256 из его консоли.

Проверки: `dotnet run --project SheriffOfNottingham.GameChecks`.

## Работа с сетью (TCP + сокеты)

Архитектура клиент–сервер. Используются классы `TcpListener` и `TcpClient`, это обёртки .NET над TCP-сокетами.

1. Сервер слушает порт `8888` на всех IPv4-интерфейсах (`TcpListener`).
2. Для каждого принятого подключения (`AcceptTcpClientAsync`) запускается отдельная асинхронная задача `HandleClientAsync`.
3. Клиент подключается через `TcpClient.ConnectAsync` и читает сообщения в фоне (`ReceiveMessagesAsync`).
4. Поверх TCP работает TLS 1.2/1.3 (`SslStream`). Клиент проверяет отпечаток SHA-256 сертификата сервера.
5. Изменения состояния игры идут по очереди (`RoomLock` на `SemaphoreSlim`).
6. Если игрок отключился во время партии, партия сбрасывается.

Тайм-аут подключения и TLS-рукопожатия: 10 секунд.

## Собственный протокол поверх TCP

Стек: `JSON-сообщения → TLS → TCP`.

**Формат:** одно сообщение равно одной строке JSON в UTF-8, в конце `\n`. TCP не хранит границы сообщений, поэтому их задаёт перевод строки. Максимальный размер: 16 КиБ.

```text
клиент → сервер:  {"type":"Market","data":{"cardIndexes":[0,3]}}
сервер → клиент:  {"Type":"Role","Data":true}
```

Клиент пишет поля с маленькой буквы, сервер с большой.

### Клиент → сервер

| type | data | Когда |
|---|---|---|
| `Join` | `nickname`, `email` | Вход за стол |
| `Market` | `cardIndexes` (0–5 карт) | Обмен карт |
| `Bag` | `cardIndexes` (1–5 карт), `announcedProduct`, `announcedCount` | Сбор мешка |
| `Inspect` | `playerIndex` | Досмотр мешка |
| `SkipInspect` | `playerIndex` | Пропуск без досмотра |

Позиции карт и мест считаются с нуля. Объявить можно `Яблоко`, `Сыр`, `Хлеб` или `Курица`.

### Сервер → клиент

| Type | Data | Кому |
|---|---|---|
| `Players` | Список игроков | Всем |
| `Start` | `null` | Всем |
| `Role` | `true`, если шериф | Каждому своё |
| `Hand` | Карты в руке | Владельцу |
| `Discard` | Сброшенные карты | Всем |
| `BagResult` | Оставшиеся карты или `null` при ошибке | Отправителю мешка |
| `Bags` | Объявления торговцев | Шерифу |
| `InspectResult` | Карты из проверенного мешка | Шерифу |
| `GameState` | Раунд, фаза, чей ход, игроки | Всем |
| `GameOver` | Итоговая таблица | Всем |
| `Error` | Сведения об ошибке | Отправителю команды |

### Порядок обмена

```text
TCP → TLS → Join ×4 → Hand, Start, Role, GameState
→ [ Market → Bag → Inspect / SkipInspect ] × 8 раундов → GameOver
```
