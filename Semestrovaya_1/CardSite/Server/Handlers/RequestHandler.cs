using System.Net;

namespace CardSite.Server.Handlers;

public abstract class RequestHandler
{
    private RequestHandler? _nextHandler;
    
    public RequestHandler SetNext(RequestHandler nextHandler)
    {
        ArgumentNullException.ThrowIfNull(nextHandler);

        _nextHandler = nextHandler;

        return nextHandler;
    }

    public abstract Task HandleAsync(HttpListenerContext context);

    protected async Task HandleNextAsync(HttpListenerContext context)
    {
        if (_nextHandler != null)
        {
            await _nextHandler.HandleAsync(context);
        }
    }

    protected static string GetPath(HttpListenerContext context)
    {
        return context.Request.Url?.AbsolutePath ?? "/";
    }

    protected static string GetMethod(HttpListenerContext context)
    {
        return context.Request.HttpMethod.ToUpperInvariant();
    }
}
