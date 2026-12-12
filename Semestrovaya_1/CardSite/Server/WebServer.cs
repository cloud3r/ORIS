using System.Net;
using CardSite.Controllers;
using CardSite.ORM;
using CardSite.Services;
using CardSite.Repositories;
using MiniTemplateEngine;
using CardSite.Services.Interfaces;
using MiniTemplateEngine.Interfaces;
using CardSite.Configuration;
using CardSite.Server.Handlers;

namespace CardSite.Server;

public class WebServer
{
    private readonly HttpListener _listener = new();
    private readonly string _wwwrootPath;
    private readonly CardSiteContext _context;
    private readonly CardsController _cardsController;
    private readonly AdminController _adminController;
    private readonly Router _router = new();
    private readonly IHtmlTemplateRenderer _templateRenderer = new TemplateEngine();
    private readonly IAuthService _authService;
    private readonly ISessionService _sessionService = new SessionService();
    private readonly AuthController _authController;
    private readonly ServerSettings _serverSettings;
    private readonly RequestHandler _pipeline;

    public WebServer()
    {
        var configuration = ConfigurationManager.GetInstance();
        _serverSettings = configuration.Server;
        
        _wwwrootPath = FindWwwroot();

        _listener.Prefixes.Add(
            $"http://{_serverSettings.Host}:{_serverSettings.Port}/");

        string connectionString =
            Environment.GetEnvironmentVariable("CARDSITE_CONNECTION_STRING")
            ?? throw new InvalidOperationException(
                "CARDSITE_CONNECTION_STRING is not configured.");

        _context = new CardSiteContext(connectionString);

        var cardRepository = new CardRepository(_context);

        ICardService cardService = new CardService(cardRepository);

        var adminUserRepository = new AdminUserRepository(_context);
        _authService = new AuthService(adminUserRepository);

        string viewsRoot = Path.Combine(
            Directory.GetParent(_wwwrootPath)!.FullName,
            "Views");

        string cardsViewsPath = Path.Combine(
            viewsRoot,
            "Cards");

        _cardsController = new CardsController(
            cardService,
            _templateRenderer,
            cardsViewsPath);

        _adminController = new AdminController(
            cardService,
            _templateRenderer,
            viewsRoot);
        
        _authController = new AuthController(
            _authService,
            _sessionService,
            _templateRenderer,
            viewsRoot);

        _router.MapGet("/", _cardsController.GetCardsPageAsync);
        _router.MapGet("/cards", _cardsController.GetCardsPageAsync);

        _router.MapGet("/api/cards", _cardsController.GetCardsAsync);
        _router.MapGet("/api/cards/{id}", _cardsController.GetCardByIdAsync);

        _router.MapGet("/cards/{id}", _cardsController.GetCardDetailsPageAsync);
        
        _router.MapGet("/admin/login", _authController.ShowLoginPageAsync);
        _router.MapPost("/admin/login", _authController.LoginAsync);
        _router.MapPost("/admin/logout", _authController.LogoutAsync);
        
        _router.MapGet("/admin", _adminController.ShowCreateCardPageAsync);
        _router.MapPost("/admin", _adminController.CreateCardAsync);
        _router.MapGet("/admin/cards", _adminController.ShowCardsAsync);
        _router.MapGet(
            "/admin/cards/edit",
            _adminController.ShowEditCardPageAsync);
        _router.MapPost(
            "/admin/cards/edit",
            _adminController.UpdateCardAsync);
        _router.MapPost(
            "/admin/cards/delete",
            _adminController.DeleteCardAsync);

        _pipeline = BuildPipeline();
    }
    
    private RequestHandler BuildPipeline()
    {
        var errorHandling = new ErrorHandlingHandler();

        errorHandling
            .SetNext(new MethodFilterHandler())
            .SetNext(new AdminAuthorizationHandler(_sessionService))
            .SetNext(new RoutingHandler(_router))
            .SetNext(new StaticFilesHandler(_wwwrootPath))
            .SetNext(new NotFoundHandler());

        return errorHandling;
    }

    private static string FindWwwroot()
    {
        string current = AppContext.BaseDirectory;

        while (!string.IsNullOrWhiteSpace(current))
        {
            string candidate = Path.Combine(current, "wwwroot");

            if (Directory.Exists(candidate))
                return candidate;

            DirectoryInfo? parent = Directory.GetParent(current);

            if (parent is null)
                break;

            current = parent.FullName;
        }

        string workingCandidate = Path.Combine(
            Directory.GetCurrentDirectory(),
            "wwwroot");

        if (Directory.Exists(workingCandidate))
            return workingCandidate;

        throw new DirectoryNotFoundException(
            "Cannot find wwwroot. Make sure wwwroot is beside the project file, " +
            "or configure it to copy to the output directory.");
    }

    public async Task StartAsync()
    {
        await _authService.EnsureInitialAdminAsync();
        
        _listener.Start();

        Console.WriteLine(
            $"CardSite server started at http://localhost:{_serverSettings.Port}/");

        while (_listener.IsListening)
        {
            try
            {
                HttpListenerContext context =
                    await _listener.GetContextAsync();

                _ = Task.Run(() => _pipeline.HandleAsync(context));
            }
            catch (HttpListenerException)
            {
                if (!_listener.IsListening)
                    break;
            }
            catch (ObjectDisposedException)
            {
                break;
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Listener error: {ex}");

                if (!_listener.IsListening)
                    break;

                await Task.Delay(100);
            }
        }

        Console.WriteLine("CardSite server stopped.");
    }

    public void Stop()
    {
        if (_listener.IsListening)
        {
            _listener.Stop();
            Console.WriteLine("Stopping CardSite server...");
        }
    }
}