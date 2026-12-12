using System.Net;
using CardSite.Server.Helpers;
using CardSite.Services.Interfaces;

namespace CardSite.Server.Handlers;

public class AdminAuthorizationHandler : RequestHandler
{
    private const string SessionCookieName = "CardSiteSession";

    private readonly ISessionService _sessionService;

    public AdminAuthorizationHandler(ISessionService sessionService)
    {
        ArgumentNullException.ThrowIfNull(sessionService);

        _sessionService = sessionService;
    }

    public override async Task HandleAsync(HttpListenerContext context)
    {
        string path = GetPath(context);

        if (IsAdminPath(path) &&
            !IsLoginPage(path) &&
            !HasValidSession(context))
        {
            HttpResponseHelper.Redirect(context, "/admin/login");
            return;
        }

        await HandleNextAsync(context);
    }

    private static bool IsAdminPath(string path)
    {
        return path.Equals("/admin", StringComparison.OrdinalIgnoreCase) ||
               path.StartsWith("/admin/", StringComparison.OrdinalIgnoreCase);
    }

    private static bool IsLoginPage(string path)
    {
        return path.Equals("/admin/login", StringComparison.OrdinalIgnoreCase);
    }

    private bool HasValidSession(HttpListenerContext context)
    {
        string? sessionToken =
            context.Request.Cookies[SessionCookieName]?.Value;

        return sessionToken != null &&
               _sessionService.GetUsername(sessionToken) != null;
    }
}
