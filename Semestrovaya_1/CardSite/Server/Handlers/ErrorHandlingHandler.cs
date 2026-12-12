using System.Net;
using CardSite.Server.Helpers;

namespace CardSite.Server.Handlers;

public class ErrorHandlingHandler : RequestHandler
{
    public override async Task HandleAsync(HttpListenerContext context)
    {
        try
        {
            await HandleNextAsync(context);
        }
        catch (Exception ex)
        {
            string path = GetPath(context);

            Console.WriteLine();
            Console.WriteLine("========== REQUEST ERROR ==========");
            Console.WriteLine($"URL: {path}");
            Console.WriteLine($"Method: {context.Request.HttpMethod}");
            Console.WriteLine($"Error: {ex}");
            Console.WriteLine("===================================");
            Console.WriteLine();

            if (path == "/")
            {
                await HttpResponseHelper.SendFallbackPageAsync(context);
                return;
            }

            HttpResponseHelper.Redirect(context, "/");
        }
    }
}
