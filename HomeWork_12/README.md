# DotAndGame — многопользовательская игра «Точка»

## Как запустить

**1. Сервер** — в cmd или PowerShell, из папки `HomeWork_12`:

```
dotnet run --project DotAndGame.Server
```

Окно с сервером не закрывайте.

**2. Игра** — запустите клиент DotAndGame (MAUI) из Rider / Visual Studio или в новом окне cmd:

```
dotnet run --project DotAndGame -f net10.0-windows10.0.19041.0
```

Введите имя, нажмите «Подключиться» и играйте. Чтобы играть вдвоём, запустите клиент ещё раз.
