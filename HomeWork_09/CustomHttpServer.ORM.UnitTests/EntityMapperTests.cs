using System.ComponentModel.DataAnnotations.Schema;
using System.Data;
using NUnit.Framework;

namespace CustomHttpServer.ORM.UnitTests;

[TestFixture]
public class EntityMapperTests
{
    private EntityMapper _mapper = null!;

    [SetUp]
    public void SetUp()
    {
        _mapper = new EntityMapper();
    }

    public class User
    {
        public int Id { get; set; }

        [Column("user_name")]
        public string Name { get; set; } = string.Empty;

        public int Age { get; set; }

        public decimal Balance { get; set; }

        public bool IsActive { get; set; }

        public int? Score { get; set; }
    }

    [Test]
    public void Map_ValidValues_MapsPropertiesCorrectly()
    {
        var table = new DataTable();

        table.Columns.Add("Id", typeof(long));
        table.Columns.Add("user_name", typeof(string));
        table.Columns.Add("Age", typeof(long));
        table.Columns.Add("Balance", typeof(double));
        table.Columns.Add("IsActive", typeof(bool));
        table.Columns.Add("Score", typeof(int));

        table.Rows.Add(
            1L,
            "Alex",
            20L,
            1500.50,
            true,
            95);

        using var reader = table.CreateDataReader();

        reader.Read();

        var user = _mapper.Map<User>(reader);

        Assert.That(user.Id, Is.EqualTo(1));
        Assert.That(user.Name, Is.EqualTo("Alex"));
        Assert.That(user.Age, Is.EqualTo(20));
        Assert.That(user.Balance, Is.EqualTo(1500.50m));
        Assert.That(user.IsActive, Is.True);
        Assert.That(user.Score, Is.EqualTo(95));
    }

    [Test]
    public void Map_NullValue_LeavesNullablePropertyNull()
    {
        var table = new DataTable();

        table.Columns.Add("Id", typeof(int));
        table.Columns.Add("user_name", typeof(string));
        table.Columns.Add("Age", typeof(int));
        table.Columns.Add("Balance", typeof(decimal));
        table.Columns.Add("IsActive", typeof(bool));
        table.Columns.Add("Score", typeof(int));

        table.Rows.Add(
            1,
            DBNull.Value,
            20,
            100m,
            true,
            DBNull.Value);

        using var reader = table.CreateDataReader();

        reader.Read();

        var user = _mapper.Map<User>(reader);

        Assert.That(user.Name, Is.Null);
        Assert.That(user.Score, Is.Null);
    }

    [Test]
    public void Map_MissingColumn_LeavesDefaultValue()
    {
        var table = new DataTable();

        table.Columns.Add("Id", typeof(int));
        table.Columns.Add("user_name", typeof(string));

        table.Rows.Add(1, "Alex");

        using var reader = table.CreateDataReader();

        reader.Read();

        var user = _mapper.Map<User>(reader);

        Assert.That(user.Id, Is.EqualTo(1));
        Assert.That(user.Name, Is.EqualTo("Alex"));
        Assert.That(user.Age, Is.EqualTo(0));
    }
}