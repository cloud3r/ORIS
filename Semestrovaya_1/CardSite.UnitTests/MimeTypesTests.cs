using CardSite.Server;

namespace CardSite.UnitTests;

[TestFixture]
public class MimeTypesTests
{
    [TestCase("index.html", "text/html; charset=utf-8")]
    [TestCase("style.css", "text/css; charset=utf-8")]
    [TestCase("app.js", "application/javascript; charset=utf-8")]
    [TestCase("data.json", "application/json; charset=utf-8")]
    [TestCase("logo.png", "image/png")]
    [TestCase("photo.jpg", "image/jpeg")]
    [TestCase("photo.jpeg", "image/jpeg")]
    [TestCase("card.webp", "image/webp")]
    [TestCase("anim.gif", "image/gif")]
    [TestCase("icon.svg", "image/svg+xml")]
    [TestCase("favicon.ico", "image/x-icon")]
    public void GetContentType_KnownExtension_ReturnsExpectedType(
        string path,
        string expected)
    {
        Assert.That(MimeTypes.GetContentType(path), Is.EqualTo(expected));
    }

    [TestCase("LOGO.PNG", "image/png")]
    [TestCase("Style.CSS", "text/css; charset=utf-8")]
    public void GetContentType_ExtensionIsCaseInsensitive(
        string path,
        string expected)
    {
        Assert.That(MimeTypes.GetContentType(path), Is.EqualTo(expected));
    }

    [Test]
    public void GetContentType_FullPath_UsesOnlyTheExtension()
    {
        string type = MimeTypes.GetContentType("wwwroot/images/cards/FB11-001.webp");

        Assert.That(type, Is.EqualTo("image/webp"));
    }

    [TestCase("archive.zip")]
    [TestCase("README")]
    [TestCase("")]
    public void GetContentType_UnknownOrMissingExtension_ReturnsOctetStream(string path)
    {
        Assert.That(
            MimeTypes.GetContentType(path),
            Is.EqualTo("application/octet-stream"));
    }
} 