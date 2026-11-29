using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using NUnit.Framework;

namespace CustomHttpServer.ORM.UnitTests;

[TestFixture]
public class SqlQueryBuilderTests
{
    private SqlQueryBuilder _builder = null!;

    [SetUp]
    public void SetUp()
    {
        _builder = new SqlQueryBuilder();
    }

    private class User
    {
        public int Id { get; set; }
        public string Name { get; set; } = string.Empty;
        public string Email { get; set; } = string.Empty;
        public int Age { get; set; }
    }

    private class Product
    {
        public int Id { get; set; }
        public string Name { get; set; } = string.Empty;
        public decimal Price { get; set; }
        public int Quantity { get; set; }
    }

    private class CustomEntity
    {
        [Key]
        [Column("user_code")]
        public int UserCode { get; set; }

        public string Name { get; set; } = string.Empty;

        [NotMapped]
        public string TemporaryData { get; set; } = string.Empty;

        public RelatedEntity? Related { get; set; }
    }

    private class RelatedEntity
    {
        public int Id { get; set; }
        public string Name { get; set; } = string.Empty;
    }

    [Test]
    public void BuildInsert_User_CreatesCorrectQuery()
    {
        var user = new User
        {
            Id = 1,
            Name = "Alex",
            Email = "alex@example.com",
            Age = 20
        };

        var query = _builder.BuildInsert("Users", user);

        Assert.That(
            query.CommandText,
            Is.EqualTo(
                "INSERT INTO \"Users\" (\"Name\", \"Email\", \"Age\") " +
                "VALUES (@p0, @p1, @p2)"));

        Assert.That(query.Parameters["p0"], Is.EqualTo("Alex"));
        Assert.That(query.Parameters["p1"], Is.EqualTo("alex@example.com"));
        Assert.That(query.Parameters["p2"], Is.EqualTo(20));
        Assert.That(query.Parameters.ContainsKey("Id"), Is.False);
    }

    [Test]
    public void BuildInsert_Product_CreatesCorrectQuery()
    {
        var product = new Product
        {
            Id = 5,
            Name = "Laptop",
            Price = 1200.50m,
            Quantity = 3
        };

        var query = _builder.BuildInsert("Products", product);

        Assert.That(
            query.CommandText,
            Is.EqualTo(
                "INSERT INTO \"Products\" (\"Name\", \"Price\", \"Quantity\") " +
                "VALUES (@p0, @p1, @p2)"));

        Assert.That(query.Parameters["p0"], Is.EqualTo("Laptop"));
        Assert.That(query.Parameters["p1"], Is.EqualTo(1200.50m));
        Assert.That(query.Parameters["p2"], Is.EqualTo(3));
    }

    [Test]
    public void BuildInsert_CustomKey_ExcludesKeyAndNonScalarProperties()
    {
        var entity = new CustomEntity
        {
            UserCode = 10,
            Name = "Alex",
            TemporaryData = "Temporary",
            Related = new RelatedEntity
            {
                Id = 1,
                Name = "Related"
            }
        };

        var query = _builder.BuildInsert("CustomEntities", entity);

        Assert.That(
            query.CommandText,
            Is.EqualTo(
                "INSERT INTO \"CustomEntities\" (\"Name\") VALUES (@p0)"));

        Assert.That(query.Parameters["p0"], Is.EqualTo("Alex"));
        Assert.That(query.Parameters.ContainsKey("UserCode"), Is.False);
        Assert.That(query.Parameters.ContainsKey("TemporaryData"), Is.False);
        Assert.That(query.Parameters.ContainsKey("Related"), Is.False);
    }

    [Test]
    public void BuildUpdate_User_DoesNotUpdateId()
    {
        var user = new User
        {
            Id = 1,
            Name = "Alex",
            Email = "new@example.com",
            Age = 21
        };

        var query = _builder.BuildUpdate("Users", 1, user);

        Assert.That(
            query.CommandText,
            Is.EqualTo(
                "UPDATE \"Users\" SET \"Name\" = @p0, " +
                "\"Email\" = @p1, \"Age\" = @p2 WHERE \"Id\" = @id"));

        Assert.That(query.Parameters.ContainsKey("id"), Is.True);
        Assert.That(query.Parameters.ContainsKey("Id"), Is.False);
    }

    [Test]
    public void BuildUpdate_CustomKey_UsesMappedColumn()
    {
        var entity = new CustomEntity
        {
            UserCode = 10,
            Name = "Updated"
        };

        var query = _builder.BuildUpdate("CustomEntities", 10, entity);

        Assert.That(
            query.CommandText,
            Is.EqualTo(
                "UPDATE \"CustomEntities\" SET \"Name\" = @p0 " +
                "WHERE \"user_code\" = @id"));

        Assert.That(query.Parameters["id"], Is.EqualTo(10));
        Assert.That(query.Parameters["p0"], Is.EqualTo("Updated"));
    }

    [Test]
    public void BuildDelete_CreatesCorrectQuery()
    {
        var query = _builder.BuildDelete("Users", 10);

        Assert.That(
            query.CommandText,
            Is.EqualTo("DELETE FROM \"Users\" WHERE \"Id\" = @id"));

        Assert.That(query.Parameters["id"], Is.EqualTo(10));
    }

    [Test]
    public void BuildDelete_CustomKey_UsesProvidedColumn()
    {
        var query = _builder.BuildDelete(
            "CustomEntities", 10, "user_code");

        Assert.That(
            query.CommandText,
            Is.EqualTo(
                "DELETE FROM \"CustomEntities\" WHERE \"user_code\" = @id"));

        Assert.That(query.Parameters["id"], Is.EqualTo(10));
    }

    [Test]
    public void BuildSelectById_CreatesCorrectQuery()
    {
        var query = _builder.BuildSelectById("Users", 10);

        Assert.That(
            query.CommandText,
            Is.EqualTo(
                "SELECT * FROM \"Users\" WHERE \"Id\" = @id"));

        Assert.That(query.Parameters["id"], Is.EqualTo(10));
    }

    [Test]
    public void BuildSelectById_CustomKey_UsesProvidedColumn()
    {
        var query = _builder.BuildSelectById(
            "CustomEntities", 10, "user_code");

        Assert.That(
            query.CommandText,
            Is.EqualTo(
                "SELECT * FROM \"CustomEntities\" WHERE \"user_code\" = @id"));

        Assert.That(query.Parameters["id"], Is.EqualTo(10));
    }

    [Test]
    public void BuildSelectAll_CreatesCorrectQuery()
    {
        var query = _builder.BuildSelectAll("Users");

        Assert.That(
            query.CommandText,
            Is.EqualTo("SELECT * FROM \"Users\""));

        Assert.That(query.Parameters, Is.Empty);
    }

    [Test]
    public void BuildInsert_NullEntity_ThrowsException()
    {
        Assert.Throws<ArgumentNullException>(() =>
            _builder.BuildInsert<User>("Users", null!));
    }

    [Test]
    public void BuildUpdate_NullEntity_ThrowsException()
    {
        Assert.Throws<ArgumentNullException>(() =>
            _builder.BuildUpdate<User>("Users", 1, null!));
    }

    [Test]
    public void BuildInsert_InvalidTableName_ThrowsException()
    {
        var user = new User { Name = "Alex" };

        Assert.Throws<ArgumentException>(() =>
            _builder.BuildInsert("Users; DROP TABLE Users", user));
    }

    [Test]
    public void BuildDelete_InvalidColumnName_ThrowsException()
    {
        Assert.Throws<ArgumentException>(() =>
            _builder.BuildDelete("Users", 1, "Id; DROP TABLE Users"));
    }

    [Test]
    public void BuildSelectById_InvalidColumnName_ThrowsException()
    {
        Assert.Throws<ArgumentException>(() =>
            _builder.BuildSelectById("Users", 1, "Id; DROP TABLE Users"));
    }
}