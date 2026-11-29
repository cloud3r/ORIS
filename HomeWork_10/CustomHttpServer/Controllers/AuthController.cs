using System.Net;
using System.Net.Mail;
using CustomHttpServer.Framework.Attributes;
using CustomHttpServer.Framework.Results;
using CustomHttpServer.Services;

namespace CustomHttpServer.Controllers;

[Controller("auth")]
public class AuthController : BaseController
{
    private const string SessionCookieName = "sessionId";

    private const string LoginUsername = "student";
    private const string LoginPassword = "test123";
    private const int UserId = 1;

    private readonly IEmailService _emailService;

    public AuthController(IEmailService emailService)
    {
        _emailService = emailService;
    }

    [Get("login")]
    public IHttpResult GetLoginPage()
    {
        return Html("""
                    <!DOCTYPE html>
                    <html lang="ru">
                    <head>
                        <meta charset="UTF-8">
                        <meta http-equiv="refresh" content="0; url=/Rockstar/">
                        <title>Redirecting...</title>
                    </head>
                    <body>
                        <p>Перенаправление на страницу авторизации...</p>
                    </body>
                    </html>
                    """);
    }

    [Post("login")]
    public IHttpResult Login(string username, string password)
    {
        if (username != LoginUsername ||
            password != LoginPassword)
        {
            return Json(
                new
                {
                    success = false,
                    message = "Неверный логин или пароль"
                },
                HttpStatusCode.Unauthorized);
        }

        string sessionId = Sessions.CreateSession(UserId);

        var cookie = new Cookie(
            SessionCookieName,
            sessionId,
            "/")
        {
            HttpOnly = true,
            Secure = Context.Request.IsSecureConnection,
            Expires = DateTime.Now.AddMinutes(30)
        };

        Context.Response.SetCookie(cookie);

        Console.WriteLine(
            $"[AUTH] Пользователь {username} авторизован.");

        return Json(new
        {
            success = true,
            message = "Авторизация успешна",
            userId = UserId
        });
    }

    [Post("logout")]
    public IHttpResult Logout()
    {
        Cookie? sessionCookie =
            Context.Request.Cookies[SessionCookieName];

        if (sessionCookie != null)
        {
            Sessions.RemoveSession(sessionCookie.Value);
        }

        var expiredCookie = new Cookie(
            SessionCookieName,
            string.Empty,
            "/")
        {
            HttpOnly = true,
            Secure = Context.Request.IsSecureConnection,
            Expires = DateTime.Now.AddDays(-1)
        };

        Context.Response.SetCookie(expiredCookie);

        Console.WriteLine("[AUTH] Пользователь вышел из системы.");

        return Json(new
        {
            success = true,
            message = "Выход выполнен успешно"
        });
    }

    [Get("send")]
    [Post("send")]
    public IHttpResult SendEmail(string to = "")
    {
        if (!MailAddress.TryCreate(to, out _))
        {
            return Json(
                new
                {
                    success = false,
                    message = "Некорректный адрес получателя"
                },
                HttpStatusCode.BadRequest);
        }

        try
        {
            _emailService.Send(
                to,
                "Тестовое письмо",
                "Тестовое сообщение от CustomHttpServer");

            return Json(new
            {
                success = true,
                message = "Сообщение отправлено"
            });
        }
        catch (Exception ex)
        {
            Console.WriteLine($"[EMAIL ERROR] {ex}");

            return Json(
                new
                {
                    success = false,
                    message = "Не удалось отправить сообщение"
                },
                HttpStatusCode.InternalServerError);
        }
    }
}