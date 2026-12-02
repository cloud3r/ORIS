using CustomHttpServer.ORM;
using NUnit.Framework;

namespace CustomHttpServer.ORM.UnitTests.Tests;

[TestFixture]
public class SqlIdentifierValidatorTests
{
    [TestCase("Users")]
    [TestCase("Products")]
    [TestCase("user_accounts")]
    [TestCase("_users")]
    [TestCase("Table123")]
    public void IsValid_ValidIdentifier_ReturnsTrue(string identifier)
    {
        Assert.That(
            SqlIdentifierValidator.IsValid(identifier),
            Is.True);
    }

    [TestCase("")]
    [TestCase(" ")]
    [TestCase("123Users")]
    [TestCase("User-Table")]
    [TestCase("Users; DROP TABLE Users")]
    [TestCase("User Table")]
    [TestCase("Users.Name")]
    public void IsValid_InvalidIdentifier_ReturnsFalse(string identifier)
    {
        Assert.That(
            SqlIdentifierValidator.IsValid(identifier),
            Is.False);
    }

    [Test]
    public void Validate_ValidIdentifier_ReturnsQuotedIdentifier()
    {
        string result = SqlIdentifierValidator.Validate("Users");

        Assert.That(result, Is.EqualTo("\"Users\""));
    }

    [Test]
    public void Validate_InvalidIdentifier_ThrowsException()
    {
        Assert.Throws<ArgumentException>(() =>
            SqlIdentifierValidator.Validate("Users; DROP TABLE Users"));
    }
}