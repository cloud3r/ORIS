using System.Reflection;
using CustomHttpServer.Controllers;
using CustomHttpServer.Framework.Attributes;
using Xunit;

namespace CustomHttpServer.UnitTests.Authentication;

public class AuthorizeAttributeTests
{
    [Fact]
    public void Profile_HasAuthorizeAttribute()
    {
        MethodInfo method = typeof(UserController)
            .GetMethod(nameof(UserController.Profile))!;

        Assert.NotNull(
            method.GetCustomAttribute<AuthorizeAttribute>());
    }

    [Fact]
    public void List_DoesNotHaveAuthorizeAttribute()
    {
        MethodInfo method = typeof(UserController)
            .GetMethod(nameof(UserController.List))!;

        Assert.Null(
            method.GetCustomAttribute<AuthorizeAttribute>());
    }

    [Fact]
    public void Create_DoesNotHaveAuthorizeAttribute()
    {
        MethodInfo method = typeof(UserController)
            .GetMethod(nameof(UserController.Create))!;

        Assert.Null(
            method.GetCustomAttribute<AuthorizeAttribute>());
    }

    [Fact]
    public void Update_DoesNotHaveAuthorizeAttribute()
    {
        MethodInfo method = typeof(UserController)
            .GetMethod(nameof(UserController.Update))!;

        Assert.Null(
            method.GetCustomAttribute<AuthorizeAttribute>());
    }

    [Fact]
    public void Delete_DoesNotHaveAuthorizeAttribute()
    {
        MethodInfo method = typeof(UserController)
            .GetMethod(nameof(UserController.Delete))!;

        Assert.Null(
            method.GetCustomAttribute<AuthorizeAttribute>());
    }

    [Fact]
    public void UserController_DoesNotHaveAuthorizeAttribute()
    {
        Assert.Null(
            typeof(UserController)
                .GetCustomAttribute<AuthorizeAttribute>());
    }
}