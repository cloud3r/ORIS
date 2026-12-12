using System.Net;
using System.Text;

namespace CardSite.Server.Helpers;

public static class HttpResponseHelper
{
    public static void Redirect(HttpListenerContext context, string location)
    {
        try
        {
            context.Response.StatusCode = (int)HttpStatusCode.Redirect;
            context.Response.RedirectLocation = location;
            context.Response.Close();
        }
        catch
        {
            try
            {
                context.Response.Abort();
            }
            catch
            {
            }
        }
    }

    private const string FallbackHtml = """
        <!DOCTYPE html>
        <html lang="en">
        <head>
            <meta charset="UTF-8">
            <meta name="viewport" content="width=device-width, initial-scale=1">
            <title>CardSite</title>
            <style>
                body {
                    margin: 0;
                    min-height: 100vh;
                    display: flex;
                    align-items: center;
                    justify-content: center;
                    background: #07131b;
                    color: white;
                    font-family: Arial, sans-serif;
                    text-align: center;
                }

                a {
                    color: #00c8e9;
                }
            </style>
        </head>
        <body>
            <main>
                <h1>CardSite is temporarily unavailable</h1>
                <p>Please try again later.</p>
                <a href="/">Try again</a>
            </main>
        </body>
        </html>
        """;

    public static async Task SendFallbackPageAsync(HttpListenerContext context)
    {
        try
        {
            byte[] bytes = Encoding.UTF8.GetBytes(FallbackHtml);

            context.Response.StatusCode = 503;
            context.Response.ContentType = "text/html; charset=utf-8";
            context.Response.ContentLength64 = bytes.Length;

            await context.Response.OutputStream.WriteAsync(bytes);

            context.Response.Close();
        }
        catch
        {
            try
            {
                context.Response.Abort();
            }
            catch
            {
            }
        }
    }
}