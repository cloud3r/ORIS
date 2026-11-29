using Npgsql;
using NUnit.Framework;

namespace CustomHttpServer.ORM.UnitTests;

[TestFixture]
public class OrmIntegrationTests
{
    private const string TableName = "OrmTestUsers";

    private OrmContext _context = null!;

    private string _connectionString = null!;

    public class TestUser
    {
        public int Id { get; set; }

        public string Name { get; set; } = string.Empty;

        public string Email { get; set; } = string.Empty;

        public int Age { get; set; }
    }

    [SetUp]
    public async Task SetUp()
    {
        _connectionString =
            Environment.GetEnvironmentVariable(
                "ORM_TEST_CONNECTION_STRING") ?? string.Empty;

        if (string.IsNullOrWhiteSpace(_connectionString))
        {
            Assert.Ignore(
                "Set ORM_TEST_CONNECTION_STRING to run PostgreSQL integration tests.");
        }

        _context = new OrmContext(_connectionString);

        await using var connection =
            new NpgsqlConnection(_connectionString);

        await connection.OpenAsync();

        await using var command = connection.CreateCommand();

        command.CommandText = $"""
            DROP TABLE IF EXISTS "{TableName}";

            CREATE TABLE "{TableName}"
            (
                "Id" INTEGER GENERATED ALWAYS AS IDENTITY PRIMARY KEY,
                "Name" TEXT NOT NULL,
                "Email" TEXT NOT NULL,
                "Age" INTEGER NOT NULL
            );
            """;

        await command.ExecuteNonQueryAsync();
    }

    [TearDown]
    public async Task TearDown()
    {
        if (string.IsNullOrWhiteSpace(_connectionString))
            return;

        await using var connection =
            new NpgsqlConnection(_connectionString);

        await connection.OpenAsync();

        await using var command = connection.CreateCommand();

        command.CommandText =
            $"DROP TABLE IF EXISTS \"{TableName}\";";

        await command.ExecuteNonQueryAsync();
    }

    [Test]
    public async Task InsertAndGetById_ReturnsInsertedUser()
    {
        var user = new TestUser
        {
            Name = "Alex",
            Email = "alex@example.com",
            Age = 20
        };

        int affectedRows =
            await _context.InsertAsync(TableName, user);

        var result =
            await _context.GetByIdAsync<TestUser>(TableName, 1);

        Assert.That(affectedRows, Is.EqualTo(1));
        Assert.That(result, Is.Not.Null);
        Assert.That(result!.Name, Is.EqualTo("Alex"));
        Assert.That(result.Email, Is.EqualTo("alex@example.com"));
        Assert.That(result.Age, Is.EqualTo(20));
    }

    [Test]
    public async Task GetAll_ReturnsAllUsers()
    {
        await _context.InsertAsync(
            TableName,
            new TestUser
            {
                Name = "Alex",
                Email = "alex@example.com",
                Age = 20
            });

        await _context.InsertAsync(
            TableName,
            new TestUser
            {
                Name = "John",
                Email = "john@example.com",
                Age = 25
            });

        var users = await _context.GetAllAsync<TestUser>(TableName);

        Assert.That(users, Has.Count.EqualTo(2));
    }

    [Test]
    public async Task Update_ChangesUser()
    {
        await _context.InsertAsync(
            TableName,
            new TestUser
            {
                Name = "Alex",
                Email = "alex@example.com",
                Age = 20
            });

        var updatedUser = new TestUser
        {
            Name = "Alex Updated",
            Email = "updated@example.com",
            Age = 21
        };

        int affectedRows =
            await _context.UpdateAsync(TableName, 1, updatedUser);

        var result =
            await _context.GetByIdAsync<TestUser>(TableName, 1);

        Assert.That(affectedRows, Is.EqualTo(1));
        Assert.That(result!.Name, Is.EqualTo("Alex Updated"));
        Assert.That(result.Age, Is.EqualTo(21));
    }

    [Test]
    public async Task Delete_RemovesUser()
    {
        await _context.InsertAsync(
            TableName,
            new TestUser
            {
                Name = "Alex",
                Email = "alex@example.com",
                Age = 20
            });

        int affectedRows =
            await _context.DeleteAsync(TableName, 1);

        var result =
            await _context.GetByIdAsync<TestUser>(TableName, 1);

        Assert.That(affectedRows, Is.EqualTo(1));
        Assert.That(result, Is.Null);
    }

    [Test]
    public async Task GetById_NonExistingId_ReturnsNull()
    {
        var result =
            await _context.GetByIdAsync<TestUser>(TableName, 999);

        Assert.That(result, Is.Null);
    }
}