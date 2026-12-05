using System.Net.Sockets;
using System.Net.Http.Headers;
using System.Net;
using System.Text;
using CardSite.Server;

namespace CardSite.UnitTests;

[TestFixture]
public class RouterHttpDispatchTests
{
    private Router _router = null!;

    [SetUp]
    public void SetUp()
    {
        _router = new Router();
    }

    private static async Task WriteTextAsync(
        HttpListenerContext context,
        string text,
        int statusCode = 200)
    {
        byte[] bytes = Encoding.UTF8.GetBytes(text);

        context.Response.StatusCode = statusCode;
        context.Response.ContentType = "text/plain; charset=utf-8";
        context.Response.ContentLength64 = bytes.Length;

        await context.Response.OutputStream.WriteAsync(bytes);

        context.Response.Close();
    }

    // Mirrors the lookup in WebServer: upper-case method + absolute path.
    private Task DispatchAsync(HttpListenerContext context)
    {
        string method = context.Request.HttpMethod.ToUpperInvariant();
        string path = context.Request.Url!.AbsolutePath;

        if (_router.TryGetHandler(method, path, out var handler))
            return handler!(context);

        return WriteTextAsync(context, "not found", 404);
    }

    [Test]
    public async Task Dispatch_GetRoute_ReturnsHandlerResponse()
    {
        using var server = new LoopbackHttpServer();

        _router.MapGet("/ping", context => WriteTextAsync(context, "pong"));

        using var response = await server.SendAsync(
            server.CreateGet("ping"),
            DispatchAsync);

        Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.OK));
        Assert.That(await response.Content.ReadAsStringAsync(), Is.EqualTo("pong"));
    }

    [Test]
    public async Task Dispatch_TemplateRoute_HandlerSeesRequestedId()
    {
        using var server = new LoopbackHttpServer();

        _router.MapGet(
            "/cards/{id}",
            context => WriteTextAsync(
                context,
                context.Request.Url!.AbsolutePath.Split('/').Last()));

        using var response = await server.SendAsync(
            server.CreateGet("cards/42"),
            DispatchAsync);

        Assert.That(await response.Content.ReadAsStringAsync(), Is.EqualTo("42"));
    }

    [Test]
    public async Task Dispatch_PostRoute_HandlerReadsSubmittedForm()
    {
        using var server = new LoopbackHttpServer();

        _router.MapPost("/save", async context =>
        {
            var form = await FormDataReader.ReadFormAsync(context.Request);

            await WriteTextAsync(
                context,
                $"{form["name"]}|{form["cardNumber"]}");
        });

        using var response = await server.SendAsync(
            server.CreateFormPost("name=Son+Goku&cardNumber=FB11-001", "save"),
            DispatchAsync);

        Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.OK));
        Assert.That(
            await response.Content.ReadAsStringAsync(),
            Is.EqualTo("Son Goku|FB11-001"));
    }

    [Test]
    public async Task Dispatch_PostToGetOnlyRoute_IsNotRouted()
    {
        using var server = new LoopbackHttpServer();

        _router.MapGet("/cards", context => WriteTextAsync(context, "list"));

        using var response = await server.SendAsync(
            server.CreateFormPost("a=1", "cards"),
            DispatchAsync);

        Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.NotFound));
    }

    [Test]
    public async Task Dispatch_UnknownPath_IsNotRouted()
    {
        using var server = new LoopbackHttpServer();

        _router.MapGet("/cards", context => WriteTextAsync(context, "list"));

        using var response = await server.SendAsync(
            server.CreateGet("nowhere"),
            DispatchAsync);

        Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.NotFound));
    }
    
    private sealed class LoopbackHttpServer : IDisposable
    {
        private static readonly TimeSpan Timeout = TimeSpan.FromSeconds(10);

        private readonly HttpListener _listener = new();
        private readonly HttpClient _client;

        public LoopbackHttpServer()
        {
            BaseUrl = $"http://127.0.0.1:{GetFreePort()}/";

            _listener.Prefixes.Add(BaseUrl);
            _listener.Start();

            _client = new HttpClient(new HttpClientHandler
            {
                AllowAutoRedirect = false,
                UseProxy = false
            });
        }

        public string BaseUrl { get; }

        public HttpRequestMessage CreateGet(string path = "")
        {
            return new HttpRequestMessage(
                HttpMethod.Get,
                BaseUrl + path.TrimStart('/'));
        }

        public HttpRequestMessage CreateFormPost(
            string body,
            string path = "",
            string? contentType = "application/x-www-form-urlencoded; charset=utf-8")
        {
            var content = new StringContent(body, Encoding.UTF8);

            content.Headers.ContentType = contentType is null
                ? null
                : MediaTypeHeaderValue.Parse(contentType);

            return new HttpRequestMessage(
                HttpMethod.Post,
                BaseUrl + path.TrimStart('/'))
            {
                Content = content
            };
        }
        
        public async Task<T> RunAsync<T>(
            HttpRequestMessage request,
            Func<HttpListenerContext, Task<T>> serverSide)
        {
            Task<HttpListenerContext> contextTask = _listener.GetContextAsync();
            Task<HttpResponseMessage> clientTask = _client.SendAsync(request);

            HttpListenerContext context = await contextTask.WaitAsync(Timeout);

            try
            {
                return await serverSide(context);
            }
            finally
            {
                CloseQuietly(context);

                try
                {
                    (await clientTask.WaitAsync(Timeout)).Dispose();
                }
                catch
                {
                }
            }
        }
        
        public async Task<HttpResponseMessage> SendAsync(
            HttpRequestMessage request,
            Func<HttpListenerContext, Task> handler)
        {
            Task<HttpListenerContext> contextTask = _listener.GetContextAsync();
            Task<HttpResponseMessage> clientTask = _client.SendAsync(request);

            HttpListenerContext context = await contextTask.WaitAsync(Timeout);

            try
            {
                await handler(context);
            }
            finally
            {
                CloseQuietly(context);
            }

            return await clientTask.WaitAsync(Timeout);
        }

        public void Dispose()
        {
            _client.Dispose();
            _listener.Close();
        }

        private static void CloseQuietly(HttpListenerContext context)
        {
            try
            {
                context.Response.Close();
            }
            catch
            {
                
            }
        }

        private static int GetFreePort()
        {
            var probe = new TcpListener(IPAddress.Loopback, 0);

            probe.Start();

            int port = ((IPEndPoint)probe.LocalEndpoint).Port;

            probe.Stop();

            return port;
        }
    }
}