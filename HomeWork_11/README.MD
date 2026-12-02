# DotAndGame

Учебный TCP-чат на C# с использованием .NET MAUI.

## Проекты

- **DotAndGame.Server** — TCP-сервер.
- **DotAndGame.Client.Console** — консольный клиент.
- **DotAndGame** — графический клиент на .NET MAUI.

## Возможности

- Подключение нескольких клиентов.
- Отправка и получение сообщений.
- Асинхронная работа.
- Обработка ошибок и отключений.

## Запуск

```powershell
dotnet run --project .\DotAndGame.Server
dotnet run --project .\DotAndGame.Client.Console
dotnet run --project .\DotAndGame\DotAndGame.csproj
```

Сервер использует порт `8888`.

**HomeWork_11**