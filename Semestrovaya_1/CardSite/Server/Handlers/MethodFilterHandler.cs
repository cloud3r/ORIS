using System.Net;
using CardSite.Server.Helpers;

namespace CardSite.Server.Handlers;

public class MethodFilterHandler : RequestHandler
{
    public override async Task HandleAsync(HttpListenerContext context)
    {
        string method = GetMethod(context);

        if (method != "GET" && method != "POST")
        {
            HttpResponseHelper.Redirect(context, "/");
            return;
        }

        await HandleNextAsync(context);
    }
}
