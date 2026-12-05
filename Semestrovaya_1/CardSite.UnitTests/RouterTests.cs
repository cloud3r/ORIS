using System.Net;
using CardSite.Server;

namespace CardSite.UnitTests;

[TestFixture]
public class RouterTests
{
    private Router _router = null!;

    [SetUp]
    public void SetUp()
    {
        _router = new Router();
    }
    
    private static Func<HttpListenerContext, Task> NewHandler()
    {
        var identity = new object();

        return context =>
        {
            GC.KeepAlive(identity);

            return Task.CompletedTask;
        };
    }

    [Test]
    public void TryGetHandler_EmptyRouter_ReturnsFalse()
    {
        bool found = _router.TryGetHandler("GET", "/", out var handler);

        Assert.That(found, Is.False);
        Assert.That(handler, Is.Null);
    }

    [Test]
    public void TryGetHandler_ExactGetRoute_ReturnsRegisteredHandler()
    {
        var registered = NewHandler();
        _router.MapGet("/cards", registered);

        bool found = _router.TryGetHandler("GET", "/cards", out var handler);

        Assert.That(found, Is.True);
        Assert.That(handler, Is.SameAs(registered));
    }

    [Test]
    public void TryGetHandler_ExactPostRoute_ReturnsRegisteredHandler()
    {
        var registered = NewHandler();
        _router.MapPost("/admin/login", registered);

        bool found = _router.TryGetHandler("POST", "/admin/login", out var handler);

        Assert.That(found, Is.True);
        Assert.That(handler, Is.SameAs(registered));
    }

    [Test]
    public void TryGetHandler_RootPath_IsSupported()
    {
        var registered = NewHandler();
        _router.MapGet("/", registered);

        bool found = _router.TryGetHandler("GET", "/", out var handler);

        Assert.That(found, Is.True);
        Assert.That(handler, Is.SameAs(registered));
    }

    [Test]
    public void TryGetHandler_SamePathDifferentMethods_ReturnsSeparateHandlers()
    {
        var getHandler = NewHandler();
        var postHandler = NewHandler();

        _router.MapGet("/admin/login", getHandler);
        _router.MapPost("/admin/login", postHandler);

        _router.TryGetHandler("GET", "/admin/login", out var foundGet);
        _router.TryGetHandler("POST", "/admin/login", out var foundPost);

        Assert.That(foundGet, Is.SameAs(getHandler));
        Assert.That(foundPost, Is.SameAs(postHandler));
    }

    [Test]
    public void TryGetHandler_WrongMethod_ReturnsFalse()
    {
        _router.MapGet("/cards", NewHandler());

        bool found = _router.TryGetHandler("POST", "/cards", out var handler);

        Assert.That(found, Is.False);
        Assert.That(handler, Is.Null);
    }

    [Test]
    public void TryGetHandler_MethodIsCaseSensitive()
    {
        // WebServer upper-cases the HTTP method before the lookup,
        // the router itself compares it exactly.
        _router.MapGet("/cards", NewHandler());

        bool found = _router.TryGetHandler("get", "/cards", out _);

        Assert.That(found, Is.False);
    }

    [Test]
    public void TryGetHandler_UnknownPath_ReturnsFalse()
    {
        _router.MapGet("/cards", NewHandler());

        bool found = _router.TryGetHandler("GET", "/products", out var handler);

        Assert.That(found, Is.False);
        Assert.That(handler, Is.Null);
    }

    [TestCase("/cards/1")]
    [TestCase("/cards/42")]
    [TestCase("/cards/FB11-001")]
    public void TryGetHandler_TemplateRoute_MatchesAnyValueInPlaceholder(string path)
    {
        var registered = NewHandler();
        _router.MapGet("/cards/{id}", registered);

        bool found = _router.TryGetHandler("GET", path, out var handler);

        Assert.That(found, Is.True);
        Assert.That(handler, Is.SameAs(registered));
    }

    [Test]
    public void TryGetHandler_TemplateRoute_PlaceholderInTheMiddle()
    {
        var registered = NewHandler();
        _router.MapGet("/admin/{section}/edit", registered);

        bool found = _router.TryGetHandler("GET", "/admin/cards/edit", out var handler);

        Assert.That(found, Is.True);
        Assert.That(handler, Is.SameAs(registered));
    }

    [TestCase("/cards")]
    [TestCase("/cards/1/extra")]
    [TestCase("/")]
    public void TryGetHandler_TemplateRoute_DifferentSegmentCount_ReturnsFalse(string path)
    {
        _router.MapGet("/cards/{id}", NewHandler());

        bool found = _router.TryGetHandler("GET", path, out _);

        Assert.That(found, Is.False);
    }

    [Test]
    public void TryGetHandler_TemplateRoute_LiteralSegmentMustMatch()
    {
        _router.MapGet("/api/cards/{id}", NewHandler());

        bool found = _router.TryGetHandler("GET", "/api/products/1", out _);

        Assert.That(found, Is.False);
    }

    [Test]
    public void TryGetHandler_TemplateRoute_WrongMethod_ReturnsFalse()
    {
        _router.MapGet("/cards/{id}", NewHandler());

        bool found = _router.TryGetHandler("POST", "/cards/1", out _);

        Assert.That(found, Is.False);
    }

    [Test]
    public void TryGetHandler_ExactRouteWinsOverTemplate()
    {
        var template = NewHandler();
        var exact = NewHandler();

        _router.MapGet("/cards/{id}", template);
        _router.MapGet("/cards/new", exact);

        _router.TryGetHandler("GET", "/cards/new", out var foundExact);
        _router.TryGetHandler("GET", "/cards/7", out var foundTemplate);

        Assert.That(foundExact, Is.SameAs(exact));
        Assert.That(foundTemplate, Is.SameAs(template));
    }

    [Test]
    public void TryGetHandler_SameRouteRegisteredTwice_LastHandlerWins()
    {
        var first = NewHandler();
        var second = NewHandler();

        _router.MapGet("/cards", first);
        _router.MapGet("/cards", second);

        _router.TryGetHandler("GET", "/cards", out var handler);

        Assert.That(handler, Is.SameAs(second));
    }

    [Test]
    public void TryGetHandler_TrailingSlash_StillMatchesRoute()
    {
        // Empty segments are ignored when comparing, so "/cards/" == "/cards".
        var registered = NewHandler();
        _router.MapGet("/cards", registered);

        bool found = _router.TryGetHandler("GET", "/cards/", out var handler);

        Assert.That(found, Is.True);
        Assert.That(handler, Is.SameAs(registered));
    }
}