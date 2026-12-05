using System.Reflection;
using CardSite.Services;

namespace CardSite.UnitTests;

[TestFixture]
public class SessionServiceTests
{
    private SessionService _sessions = null!;

    [SetUp]
    public void SetUp()
    {
        _sessions = new SessionService();
    }
    
    private object GetStoredSession(string token)
    {
        FieldInfo field = typeof(SessionService).GetField(
            "_sessions",
            BindingFlags.Instance | BindingFlags.NonPublic)!;

        object dictionary = field.GetValue(_sessions)!;

        MethodInfo tryGetValue = dictionary.GetType().GetMethod("TryGetValue")!;

        var args = new object?[] { token, null };

        bool found = (bool)tryGetValue.Invoke(dictionary, args)!;

        Assert.That(found, Is.True, "session should be stored");

        return args[1]!;
    }

    private static DateTime GetExpiresAt(object session) =>
        (DateTime)session.GetType().GetProperty("ExpiresAt")!.GetValue(session)!;

    private static void SetExpiresAt(object session, DateTime value) =>
        session.GetType().GetProperty("ExpiresAt")!.SetValue(session, value);

    [Test]
    public void CreateSession_ReturnsUrlSafeToken()
    {
        string token = _sessions.CreateSession("admin");
        
        Assert.That(token, Has.Length.EqualTo(43));
        Assert.That(token, Does.Match("^[A-Za-z0-9_-]+$"));
    }

    [Test]
    public void CreateSession_TokensAreUnique()
    {
        var tokens = Enumerable
            .Range(0, 1000)
            .Select(_ => _sessions.CreateSession("admin"))
            .ToList();

        Assert.That(tokens.Distinct().Count(), Is.EqualTo(1000));
    }

    [Test]
    public void CreateSession_SameUserTwice_CreatesTwoIndependentSessions()
    {
        string first = _sessions.CreateSession("admin");
        string second = _sessions.CreateSession("admin");

        Assert.That(first, Is.Not.EqualTo(second));
        Assert.That(_sessions.GetUsername(first), Is.EqualTo("admin"));
        Assert.That(_sessions.GetUsername(second), Is.EqualTo("admin"));
    }

    [Test]
    public void GetUsername_ValidToken_ReturnsUsername()
    {
        string token = _sessions.CreateSession("admin");

        Assert.That(_sessions.GetUsername(token), Is.EqualTo("admin"));
    }

    [TestCase("")]
    [TestCase("not-a-real-token")]
    public void GetUsername_UnknownToken_ReturnsNull(string token)
    {
        Assert.That(_sessions.GetUsername(token), Is.Null);
    }

    [Test]
    public void RemoveSession_InvalidatesOnlyThatToken()
    {
        string removed = _sessions.CreateSession("admin");
        string kept = _sessions.CreateSession("editor");

        _sessions.RemoveSession(removed);

        Assert.That(_sessions.GetUsername(removed), Is.Null);
        Assert.That(_sessions.GetUsername(kept), Is.EqualTo("editor"));
    }

    [Test]
    public void RemoveSession_UnknownToken_DoesNotThrow()
    {
        Assert.DoesNotThrow(() => _sessions.RemoveSession("missing"));
    }

    [Test]
    public void CreateSession_ExpiresInAboutEightHours()
    {
        string token = _sessions.CreateSession("admin");

        TimeSpan lifetime = GetExpiresAt(GetStoredSession(token)) - DateTime.UtcNow;

        Assert.That(lifetime, Is.GreaterThan(TimeSpan.FromHours(7.9)));
        Assert.That(lifetime, Is.LessThanOrEqualTo(TimeSpan.FromHours(8)));
    }

    [Test]
    public void GetUsername_ExpiredSession_ReturnsNull()
    {
        string token = _sessions.CreateSession("admin");

        SetExpiresAt(GetStoredSession(token), DateTime.UtcNow.AddMinutes(-1));

        Assert.That(_sessions.GetUsername(token), Is.Null);
    }

    [Test]
    public void GetUsername_ExpiredSession_IsRemovedFromStore()
    {
        string token = _sessions.CreateSession("admin");

        SetExpiresAt(GetStoredSession(token), DateTime.UtcNow.AddMinutes(-1));

        _sessions.GetUsername(token);

        // second call must still say "no session" (and not resurrect it)
        Assert.That(_sessions.GetUsername(token), Is.Null);
    }

    [Test]
    public void CreateSession_ParallelCalls_AllSessionsAreStored()
    {
        var tokens = new System.Collections.Concurrent.ConcurrentBag<string>();

        Parallel.For(0, 200, i => tokens.Add(_sessions.CreateSession($"user{i}")));

        Assert.That(tokens.Distinct().Count(), Is.EqualTo(200));
        Assert.That(
            tokens.All(token => _sessions.GetUsername(token) != null),
            Is.True);
    }
}