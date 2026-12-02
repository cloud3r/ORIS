\# HomeWork\_9



Учебный проект на C# / .NET 10: собственный HTTP-сервер, ORM для PostgreSQL и движок HTML-шаблонов.



\## Структура



\- `CustomHttpServer` — HTTP-сервер, контроллеры и маршрутизация.

\- `CustomHttpServer.ORM` — собственная ORM для PostgreSQL.

\- `CustomHttpServer.ORM.UnitTests` — тесты ORM.

\- `CustomHttpServer.UnitTests` — тесты сервера.

\- `MiniTemplateEngine` — движок HTML-шаблонов.



\## Запуск



Требуется .NET 10 SDK и PostgreSQL.



Задайте строку подключения в PowerShell:



```powershell

$env:HOMEWORK9\_CONNECTION\_STRING = "Host=localhost;Port=5432;Database=orm\_test;Username=postgres;Password=YOUR\_PASSWORD"

```



Сборка и запуск:



```powershell

dotnet restore

dotnet build

dotnet run --project CustomHttpServer

```



Сервер доступен по адресу `http://127.0.0.1:8888/`.



\## Тестирование



```powershell

dotnet test

```



Последний результат: \*\*133 теста успешно, 0 ошибок\*\*.



\## Конфигурация



Секретные данные задаются через переменные окружения и не хранятся в репозитории.

