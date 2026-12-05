using System.Net.Sockets;
using System.Net.Http.Headers;
using System.Net;
using System.Text;
using CardSite.Server;

namespace CardSite.UnitTests;

[TestFixture]
public class FormDataReaderTests
{
    private const int MaxFormSize = 64 * 1024;

    private static Task<Dictionary<string, string>> ReadFormAsync(
        LoopbackHttpServer server,
        string body,
        string? contentType = "application/x-www-form-urlencoded; charset=utf-8")
    {
        return server.RunAsync(
            server.CreateFormPost(body, contentType: contentType),
            context => FormDataReader.ReadFormAsync(context.Request));
    }

    private static Task<Dictionary<string, List<string>>> ReadFormValuesAsync(
        LoopbackHttpServer server,
        string body,
        string? contentType = "application/x-www-form-urlencoded; charset=utf-8")
    {
        return server.RunAsync(
            server.CreateFormPost(body, contentType: contentType),
            context => FormDataReader.ReadFormValuesAsync(context.Request));
    }

    [Test]
    public async Task ReadFormAsync_SimpleFields_ReturnsValues()
    {
        using var server = new LoopbackHttpServer();

        var form = await ReadFormAsync(server, "name=Son+Goku&cardNumber=FB11-001");

        Assert.That(form, Has.Count.EqualTo(2));
        Assert.That(form["name"], Is.EqualTo("Son Goku"));
        Assert.That(form["cardNumber"], Is.EqualTo("FB11-001"));
    }

    [Test]
    public async Task ReadFormAsync_PercentEncodedUtf8_IsDecoded()
    {
        using var server = new LoopbackHttpServer();

        var form = await ReadFormAsync(
            server,
            "name=%D0%93%D0%BE%D0%BA%D1%83&note=A%26B%3DC");

        Assert.That(form["name"], Is.EqualTo("Гоку"));
        Assert.That(form["note"], Is.EqualTo("A&B=C"));
    }

    [Test]
    public async Task ReadFormAsync_KeysAreCaseInsensitive()
    {
        using var server = new LoopbackHttpServer();

        var form = await ReadFormAsync(server, "CardNumber=FB11-001");

        Assert.That(form["cardnumber"], Is.EqualTo("FB11-001"));
        Assert.That(form["CARDNUMBER"], Is.EqualTo("FB11-001"));
    }

    [Test]
    public async Task ReadFormAsync_EmptyValue_ReturnsEmptyString()
    {
        using var server = new LoopbackHttpServer();

        var form = await ReadFormAsync(server, "name=&rarityId=3");

        Assert.That(form["name"], Is.EqualTo(string.Empty));
        Assert.That(form["rarityId"], Is.EqualTo("3"));
    }

    [Test]
    public async Task ReadFormAsync_FieldWithoutEqualsSign_ReturnsEmptyString()
    {
        using var server = new LoopbackHttpServer();

        var form = await ReadFormAsync(server, "flag&name=x");

        Assert.That(form["flag"], Is.EqualTo(string.Empty));
        Assert.That(form["name"], Is.EqualTo("x"));
    }

    [Test]
    public async Task ReadFormAsync_ValueContainingEqualsSign_KeepsEverythingAfterFirstOne()
    {
        using var server = new LoopbackHttpServer();

        var form = await ReadFormAsync(server, "token=a=b=c");

        Assert.That(form["token"], Is.EqualTo("a=b=c"));
    }

    [Test]
    public async Task ReadFormAsync_EmptyBody_ReturnsEmptyDictionary()
    {
        using var server = new LoopbackHttpServer();

        var form = await ReadFormAsync(server, "");

        Assert.That(form, Is.Empty);
    }

    [Test]
    public async Task ReadFormAsync_EmptyPairsAndEmptyKeys_AreSkipped()
    {
        using var server = new LoopbackHttpServer();

        var form = await ReadFormAsync(server, "&&=orphan&name=x&");

        Assert.That(form, Has.Count.EqualTo(1));
        Assert.That(form["name"], Is.EqualTo("x"));
    }
    

    [Test]
    public void ReadFormAsync_DuplicateField_ThrowsInvalidOperationException()
    {
        using var server = new LoopbackHttpServer();

        var ex = Assert.ThrowsAsync<InvalidOperationException>(
            () => ReadFormAsync(server, "traitIds=1&traitIds=2"));

        Assert.That(ex!.Message, Does.Contain("traitIds"));
    }
    

    [Test]
    public async Task ReadFormValuesAsync_RepeatedField_ReturnsAllValuesInOrder()
    {
        using var server = new LoopbackHttpServer();

        var form = await ReadFormValuesAsync(
            server,
            "traitIds=3&name=x&traitIds=1&traitIds=2");

        Assert.That(form["traitIds"], Is.EqualTo(new[] { "3", "1", "2" }));
        Assert.That(form["name"], Is.EqualTo(new[] { "x" }));
    }

    [Test]
    public async Task ReadFormValuesAsync_RepeatedFieldWithDifferentCase_IsMerged()
    {
        using var server = new LoopbackHttpServer();

        var form = await ReadFormValuesAsync(server, "TraitIds=1&traitids=2");

        Assert.That(form, Has.Count.EqualTo(1));
        Assert.That(form["traitIds"], Has.Count.EqualTo(2));
    }
    

    [Test]
    public void ReadFormValuesAsync_WrongContentType_ThrowsInvalidOperationException()
    {
        using var server = new LoopbackHttpServer();

        var ex = Assert.ThrowsAsync<InvalidOperationException>(
            () => ReadFormValuesAsync(server, "{\"name\":\"x\"}", "application/json"));

        Assert.That(ex!.Message, Does.Contain("content type"));
    }

    [Test]
    public void ReadFormValuesAsync_MissingContentType_ThrowsInvalidOperationException()
    {
        using var server = new LoopbackHttpServer();

        Assert.ThrowsAsync<InvalidOperationException>(
            () => ReadFormValuesAsync(server, "name=x", contentType: null));
    }

    [Test]
    public async Task ReadFormValuesAsync_ContentTypeCheckIsCaseInsensitive()
    {
        using var server = new LoopbackHttpServer();

        var form = await ReadFormValuesAsync(
            server,
            "name=x",
            "APPLICATION/X-WWW-FORM-URLENCODED; charset=utf-8");

        Assert.That(form["name"], Is.EqualTo(new[] { "x" }));
    }

    [Test]
    public async Task ReadFormValuesAsync_ContentTypeWithoutCharset_IsAccepted()
    {
        using var server = new LoopbackHttpServer();

        var form = await ReadFormValuesAsync(
            server,
            "name=x",
            "application/x-www-form-urlencoded");

        Assert.That(form["name"], Is.EqualTo(new[] { "x" }));
    }

    [Test]
    public void ReadFormValuesAsync_DeclaredLengthOverLimit_ThrowsInvalidOperationException()
    {
        using var server = new LoopbackHttpServer();

        string body = "a=" + new string('x', MaxFormSize);

        var ex = Assert.ThrowsAsync<InvalidOperationException>(
            () => ReadFormValuesAsync(server, body));

        Assert.That(ex!.Message, Does.Contain("too large"));
    }

    [Test]
    public async Task ReadFormValuesAsync_BodyExactlyAtLimit_IsAccepted()
    {
        using var server = new LoopbackHttpServer();

        string body = "a=" + new string('x', MaxFormSize - 2);

        var form = await ReadFormValuesAsync(server, body);

        Assert.That(form["a"][0], Has.Length.EqualTo(MaxFormSize - 2));
    }

    [Test]
    public void ReadFormValuesAsync_ChunkedBodyOverLimit_IsStoppedWhileReading()
    {
        using var server = new LoopbackHttpServer();

        byte[] bytes = Encoding.UTF8.GetBytes(
            "a=" + new string('x', MaxFormSize + 1024));

        var request = new HttpRequestMessage(HttpMethod.Post, server.BaseUrl)
        {
            Content = new UnknownLengthContent(
                bytes,
                "application/x-www-form-urlencoded; charset=utf-8")
        };

        request.Headers.TransferEncodingChunked = true;

        var ex = Assert.ThrowsAsync<InvalidOperationException>(
            () => server.RunAsync(
                request,
                context => FormDataReader.ReadFormValuesAsync(context.Request)));

        Assert.That(ex!.Message, Does.Contain("too large"));
    }

    // ---------- arguments ----------

    [Test]
    public void ReadFormValuesAsync_NullRequest_ThrowsArgumentNullException()
    {
        Assert.ThrowsAsync<ArgumentNullException>(
            () => FormDataReader.ReadFormValuesAsync(null!));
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
    
    private sealed class UnknownLengthContent : HttpContent
    {
        private readonly byte[] _bytes;

        public UnknownLengthContent(byte[] bytes, string contentType)
        {
            _bytes = bytes;
            Headers.ContentType = MediaTypeHeaderValue.Parse(contentType);
        }

        protected override Task SerializeToStreamAsync(
            Stream stream,
            TransportContext? context)
        {
            return stream.WriteAsync(_bytes, 0, _bytes.Length);
        }

        protected override bool TryComputeLength(out long length)
        {
            length = -1;

            return false;
        }
    }
}