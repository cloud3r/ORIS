using CustomHttpServer.Framework.Authentication;
using Xunit;

namespace CustomHttpServer.UnitTests.Authentication;

public class UserSessionServiceTests
{
    [Fact]
    public void CreateSession_ValidUserId_ReturnsSessionId()
    {
        var service = new UserSessionService();

        string sessionId = service.CreateSession(1);

        Assert.False(string.IsNullOrWhiteSpace(sessionId));
    }

    [Fact]
    public void CreateSession_ValidUserId_CanGetUserId()
    {
        var service = new UserSessionService();

        string sessionId = service.CreateSession(42);

        int? userId = service.GetUserId(sessionId);

        Assert.Equal(42, userId);
    }

    [Fact]
    public void CreateSession_InvalidUserId_ThrowsException()
    {
        var service = new UserSessionService();

        Assert.Throws<ArgumentOutOfRangeException>(
            () => service.CreateSession(0));

        Assert.Throws<ArgumentOutOfRangeException>(
            () => service.CreateSession(-1));
    }

    [Fact]
    public void CreateSession_CreatesUniqueSessionIds()
    {
        var service = new UserSessionService();

        string firstSession = service.CreateSession(1);
        string secondSession = service.CreateSession(1);

        Assert.NotEqual(firstSession, secondSession);
    }

    [Fact]
    public void GetUserId_UnknownSession_ReturnsNull()
    {
        var service = new UserSessionService();

        int? userId = service.GetUserId("unknown-session");

        Assert.Null(userId);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData(" ")]
    public void GetUserId_InvalidSessionId_ReturnsNull(string? sessionId)
    {
        var service = new UserSessionService();

        Assert.Null(service.GetUserId(sessionId));
    }

    [Fact]
    public void RemoveSession_ExistingSession_RemovesIt()
    {
        var service = new UserSessionService();

        string sessionId = service.CreateSession(10);

        service.RemoveSession(sessionId);

        Assert.Null(service.GetUserId(sessionId));
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData(" ")]
    public void RemoveSession_InvalidSessionId_DoesNotThrow(string? sessionId)
    {
        var service = new UserSessionService();

        service.RemoveSession(sessionId);
    }

    [Fact]
    public async Task GetUserId_ExpiredSession_ReturnsNull()
    {
        var service = new UserSessionService(
            TimeSpan.FromMilliseconds(50));

        string sessionId = service.CreateSession(1);

        await Task.Delay(150);

        Assert.Null(service.GetUserId(sessionId));
    }

    [Fact]
    public void Constructor_InvalidLifetime_ThrowsException()
    {
        Assert.Throws<ArgumentOutOfRangeException>(
            () => new UserSessionService(TimeSpan.Zero));

        Assert.Throws<ArgumentOutOfRangeException>(
            () => new UserSessionService(TimeSpan.FromSeconds(-1)));
    }
}