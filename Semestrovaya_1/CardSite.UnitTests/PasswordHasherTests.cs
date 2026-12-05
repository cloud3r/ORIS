using System.Security.Cryptography;
using CardSite.Services;

namespace CardSite.UnitTests;

[TestFixture]
public class PasswordHasherTests
{
    private const string Password = "CorrectHorse-42";

    private string _hash = null!;
    
    [OneTimeSetUp]
    public void OneTimeSetUp()
    {
        _hash = PasswordHasher.HashPassword(Password);
    }

    [Test]
    public void HashPassword_ReturnsFourPartsInExpectedFormat()
    {
        string[] parts = _hash.Split('$');

        Assert.That(parts, Has.Length.EqualTo(4));
        Assert.That(parts[0], Is.EqualTo("PBKDF2"));
        Assert.That(parts[1], Is.EqualTo("600000"));
        Assert.That(Convert.FromBase64String(parts[2]), Has.Length.EqualTo(16));
        Assert.That(Convert.FromBase64String(parts[3]), Has.Length.EqualTo(32));
    }

    [Test]
    public void HashPassword_DoesNotContainThePlainPassword()
    {
        Assert.That(_hash, Does.Not.Contain(Password));
    }

    [Test]
    public void HashPassword_SamePasswordTwice_UsesDifferentSalt()
    {
        string second = PasswordHasher.HashPassword(Password);

        Assert.That(second, Is.Not.EqualTo(_hash));
        Assert.That(second.Split('$')[2], Is.Not.EqualTo(_hash.Split('$')[2]));
    }

    [TestCase(null)]
    [TestCase("")]
    [TestCase("   ")]
    public void HashPassword_NullOrWhitespace_Throws(string? password)
    {
        Assert.Catch<ArgumentException>(() => PasswordHasher.HashPassword(password!));
    }
    

    [Test]
    public void VerifyPassword_CorrectPassword_ReturnsTrue()
    {
        Assert.That(PasswordHasher.VerifyPassword(Password, _hash), Is.True);
    }

    [TestCase("WrongPassword")]
    [TestCase("correcthorse-42")]
    [TestCase("CorrectHorse-42 ")]
    public void VerifyPassword_WrongPassword_ReturnsFalse(string attempt)
    {
        Assert.That(PasswordHasher.VerifyPassword(attempt, _hash), Is.False);
    }

    [TestCase(null, "hash")]
    [TestCase("", "hash")]
    [TestCase("   ", "hash")]
    [TestCase("password", null)]
    [TestCase("password", "")]
    [TestCase("password", "   ")]
    public void VerifyPassword_EmptyArguments_ReturnsFalse(
        string? password,
        string? storedHash)
    {
        Assert.That(
            PasswordHasher.VerifyPassword(password!, storedHash!),
            Is.False);
    }

    [TestCase("garbage")]
    [TestCase("PBKDF2$600000$AAAA")]
    [TestCase("PBKDF2$600000$AAAA$AAAA$AAAA")]
    [TestCase("MD5$600000$AAAA$AAAA")]
    [TestCase("PBKDF2$notanumber$AAAA$AAAA")]
    [TestCase("PBKDF2$600000$!!!$!!!")]
    public void VerifyPassword_MalformedHash_ReturnsFalseWithoutThrowing(
        string storedHash)
    {
        bool result = false;

        Assert.DoesNotThrow(
            () => result = PasswordHasher.VerifyPassword(Password, storedHash));

        Assert.That(result, Is.False);
    }

    [TestCase(99_999)]
    [TestCase(1_000_001)]
    public void VerifyPassword_IterationsOutOfAllowedRange_ReturnsFalse(
        int iterations)
    {
        string salt = Convert.ToBase64String(new byte[16]);
        string hash = Convert.ToBase64String(new byte[32]);

        string stored = $"PBKDF2${iterations}${salt}${hash}";

        Assert.That(PasswordHasher.VerifyPassword(Password, stored), Is.False);
    }

    [Test]
    public void VerifyPassword_UsesIterationCountStoredInTheHash()
    {
        byte[] salt = RandomNumberGenerator.GetBytes(16);

        byte[] hash = Rfc2898DeriveBytes.Pbkdf2(
            Password,
            salt,
            100_000,
            HashAlgorithmName.SHA256,
            32);

        string stored =
            $"PBKDF2$100000${Convert.ToBase64String(salt)}${Convert.ToBase64String(hash)}";

        Assert.That(PasswordHasher.VerifyPassword(Password, stored), Is.True);
        Assert.That(PasswordHasher.VerifyPassword("other", stored), Is.False);
    }

    [Test]
    public void VerifyPassword_TamperedHashPart_ReturnsFalse()
    {
        string[] parts = _hash.Split('$');

        parts[3] = Convert.ToBase64String(RandomNumberGenerator.GetBytes(32));

        string tampered = string.Join('$', parts);

        Assert.That(PasswordHasher.VerifyPassword(Password, tampered), Is.False);
    }

    [Test]
    public void VerifyPassword_HashFromAnotherSalt_StillVerifiesItsOwnPassword()
    {
        string other = PasswordHasher.HashPassword("another-password");

        Assert.That(PasswordHasher.VerifyPassword("another-password", other), Is.True);
        Assert.That(PasswordHasher.VerifyPassword(Password, other), Is.False);
    }
}