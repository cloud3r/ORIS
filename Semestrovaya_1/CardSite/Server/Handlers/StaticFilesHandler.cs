using System.Net;
using CardSite.Server.Helpers;

namespace CardSite.Server.Handlers;

public class StaticFilesHandler : RequestHandler
{
    private readonly string _wwwrootPath;

    public StaticFilesHandler(string wwwrootPath)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(wwwrootPath);

        _wwwrootPath = wwwrootPath;
    }

    public override async Task HandleAsync(HttpListenerContext context)
    {
        if (GetMethod(context) != "GET")
        {
            await HandleNextAsync(context);
            return;
        }

        HttpListenerResponse response = context.Response;

        string relativePath = Uri.UnescapeDataString(
                GetPath(context))
            .TrimStart('/');
        
        string? filePath = UriHelper.ResolveSafePath(
            relativePath,
            _wwwrootPath);

        if (filePath == null || !File.Exists(filePath))
        {
            await HandleNextAsync(context);
            return;
        }

        byte[] buffer = await File.ReadAllBytesAsync(filePath);

        response.StatusCode = (int)HttpStatusCode.OK;
        response.ContentType = MimeTypes.GetContentType(filePath);
        response.ContentLength64 = buffer.Length;

        await response.OutputStream.WriteAsync(buffer);

        response.Close();
    }
}
