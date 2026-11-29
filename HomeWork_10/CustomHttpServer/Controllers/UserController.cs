using System.Net;
using CustomHttpServer.Framework.Attributes;
using CustomHttpServer.Framework.Results;
using CustomHttpServer.Models;
using CustomHttpServer.ORM;

namespace CustomHttpServer.Controllers;

[Controller]
public class UserController : BaseController
{
    private readonly IOrmContext _ormContext;

    public UserController(IOrmContext ormContext)
    {
        _ormContext = ormContext;
    }

    [Get]
    [Authorize]
    public IHttpResult Profile()
    {
        Cookie? sessionCookie =
            Context.Request.Cookies["sessionId"];

        int? userId = Sessions.GetUserId(sessionCookie?.Value);

        if (!userId.HasValue)
        {
            return Json(
                new
                {
                    success = false,
                    message = "Сеанс недействителен или истёк."
                },
                HttpStatusCode.Unauthorized);
        }

        var courses = new[]
        {
            new { Name = "ORIS", Hours = 72, Passed = true },
            new { Name = "Базы данных", Hours = 54, Passed = false },
            new { Name = "Алгоритмы", Hours = 90, Passed = true }
        };

        var model = new
        {
            Title = "Профиль пользователя",
            UserId = userId.Value,
            User = new
            {
                Name = "Тестовый Студент",
                Email = "student@example.com",
                Role = "Студент",
                IsActive = true
            },
            Courses = courses,
            HasCourses = courses.Length > 0
        };

        return Page("Profile", model);
    }

    [Get]
    public async Task<IHttpResult> List()
    {
        List<User> users =
            await _ormContext.GetAllAsync<User>("users");

        var model = new
        {
            Title = "Список пользователей",
            Users = users.Select(user => new
            {
                user.Name,
                user.Email,
                user.Age,
                IsActive = true,
                Roles = Array.Empty<string>()
            }).ToList()
        };

        return Page("List", model);
    }

    [Post]
    public async Task<IHttpResult> Create(
        string name,
        string email,
        int age)
    {
        if (string.IsNullOrWhiteSpace(name) ||
            string.IsNullOrWhiteSpace(email) ||
            age < 0)
        {
            return Text(
                "Некорректные данные пользователя.",
                HttpStatusCode.BadRequest);
        }

        var user = new User
        {
            Name = name,
            Email = email,
            Age = age
        };

        int affectedRows =
            await _ormContext.InsertAsync("users", user);

        if (affectedRows == 0)
        {
            return Text(
                "Не удалось создать пользователя.",
                HttpStatusCode.InternalServerError);
        }

        return Text(
            "Пользователь успешно добавлен!",
            HttpStatusCode.Created);
    }

    [Post]
    public async Task<IHttpResult> Update(
        int id,
        string name,
        string email,
        int age)
    {
        if (string.IsNullOrWhiteSpace(name) ||
            string.IsNullOrWhiteSpace(email) ||
            age < 0)
        {
            return Text(
                "Некорректные данные пользователя.",
                HttpStatusCode.BadRequest);
        }

        var user = new User
        {
            Id = id,
            Name = name,
            Email = email,
            Age = age
        };

        int affectedRows =
            await _ormContext.UpdateAsync("users", id, user);

        if (affectedRows == 0)
        {
            return Text(
                "Пользователь не найден.",
                HttpStatusCode.NotFound);
        }

        return Text("Пользователь успешно обновлён!");
    }

    [Post]
    public async Task<IHttpResult> Delete(int id)
    {
        int affectedRows =
            await _ormContext.DeleteAsync("users", id);

        if (affectedRows == 0)
        {
            return Text(
                "Пользователь не найден.",
                HttpStatusCode.NotFound);
        }

        return Text("Пользователь успешно удалён!");
    }
}