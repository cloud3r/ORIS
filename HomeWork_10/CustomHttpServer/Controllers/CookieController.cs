using System.Net;
using CustomHttpServer.Framework.Attributes;
using CustomHttpServer.Framework.Results;

namespace CustomHttpServer.Controllers;

[Controller("cookie")]
public class CookieController : BaseController
{
    [Get("set")]
    public IHttpResult SetCookie(string name = "testCookie", string value = "Hello")
    {
        if (!IsValidCookieName(name))
        {
            return Json(
                new
                {
                    success = false,
                    message = "Некорректное имя Cookie"
                },
                HttpStatusCode.BadRequest);
        }

        try
        {
            var cookie = new Cookie(name, value, "/")
            {
                HttpOnly = true,
                Secure = Context.Request.IsSecureConnection,
                Expires = DateTime.Now.AddMinutes(30)
            };

            Context.Response.SetCookie(cookie);

            return Json(new
            {
                success = true,
                message = "Cookie успешно создана",
                name,
                value,
                expiresInMinutes = 30
            });
        }
        catch (Exception ex)
        {
            Console.WriteLine($"[COOKIE ERROR] {ex}");

            return Json(
                new
                {
                    success = false,
                    message = "Не удалось создать Cookie"
                },
                HttpStatusCode.InternalServerError);
        }
    }

    [Get("get")]
    public IHttpResult GetCookie(string name = "testCookie")
    {
        if (!IsValidCookieName(name))
        {
            return Json(
                new
                {
                    success = false,
                    message = "Некорректное имя Cookie"
                },
                HttpStatusCode.BadRequest);
        }

        Cookie? cookie = Context.Request.Cookies[name];

        if (cookie == null)
        {
            return Json(
                new
                {
                    success = false,
                    message = "Cookie не найдена",
                    name
                },
                HttpStatusCode.NotFound);
        }

        return Json(new
        {
            success = true,
            name = cookie.Name,
            value = cookie.Value
        });
    }

    [Get("delete")]
    public IHttpResult DeleteCookie(string name = "testCookie")
    {
        if (!IsValidCookieName(name))
        {
            return Json(
                new
                {
                    success = false,
                    message = "Некорректное имя Cookie"
                },
                HttpStatusCode.BadRequest);
        }

        var cookie = new Cookie(name, string.Empty, "/")
        {
            Expires = DateTime.Now.AddDays(-1),
            HttpOnly = true,
            Secure = Context.Request.IsSecureConnection
        };

        Context.Response.SetCookie(cookie);

        return Json(new
        {
            success = true,
            message = "Cookie удалена",
            name
        });
    }

    private static bool IsValidCookieName(string name)
    {
        return !string.IsNullOrWhiteSpace(name) &&
               name.Length <= 256 &&
               name.All(c =>
                   char.IsAsciiLetterOrDigit(c) ||
                   c == '-' ||
                   c == '_');
    }
}