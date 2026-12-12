using System.Net;
using CardSite.Server.Helpers;

namespace CardSite.Server.Handlers;

public class NotFoundHandler : RequestHandler
{
    public override Task HandleAsync(HttpListenerContext context)
    {
        HttpResponseHelper.Redirect(context, "/");

        return Task.CompletedTask;
    }
}
