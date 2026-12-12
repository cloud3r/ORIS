using System.Net;

namespace CardSite.Server.Handlers;

public class RoutingHandler : RequestHandler
{
    private readonly Router _router;

    public RoutingHandler(Router router)
    {
        ArgumentNullException.ThrowIfNull(router);

        _router = router;
    }

    public override async Task HandleAsync(HttpListenerContext context)
    {
        if (_router.TryGetHandler(
                GetMethod(context),
                GetPath(context),
                out var handler))
        {
            await handler!(context);
            return;
        }

        await HandleNextAsync(context);
    }
}
