using DotAndGame.Shared;

namespace DotAndGame.Server.UnitTests;

[TestClass]
public class GameStateTests
{
    private GameState _state = null!;

    [TestInitialize]
    public void Setup()
    {
        _state = new GameState();
    }

    [TestMethod]
    public void AddPlayer_FirstPlayer_GetsFirstPaletteColor()
    {
        Player alex = _state.AddPlayer("Alex");

        Assert.AreEqual(GameState.Palette[0], alex.Color);
        Assert.IsFalse(string.IsNullOrEmpty(alex.Id));
        Assert.AreEqual("Alex", alex.Name);
    }

    [TestMethod]
    public void AddPlayer_TwoPlayers_GetDifferentColors()
    {
        Player alex = _state.AddPlayer("Alex");
        Player maria = _state.AddPlayer("Maria");

        Assert.AreNotEqual(alex.Color, maria.Color);
        Assert.AreNotEqual(alex.Id, maria.Id);
    }

    [TestMethod]
    public void AddPlayer_MorePlayersThanPalette_AllColorsStayUnique()
    {
        int count = GameState.Palette.Count + 10;

        var colors = Enumerable.Range(0, count)
            .Select(i => _state.AddPlayer($"Player{i}").Color)
            .ToList();

        Assert.AreEqual(count, colors.Distinct(StringComparer.OrdinalIgnoreCase).Count());
    }

    [TestMethod]
    public void AddPlayer_ConcurrentJoins_ColorsAndIdsAreUnique()
    {
        const int count = 50;
        var players = new Player[count];

        Parallel.For(0, count, i => players[i] = _state.AddPlayer($"P{i}"));

        Assert.AreEqual(count, _state.PlayerCount);
        Assert.AreEqual(count, players.Select(p => p.Color).Distinct().Count());
        Assert.AreEqual(count, players.Select(p => p.Id).Distinct().Count());
    }

    [TestMethod]
    public void AddPlayer_AfterPlayerLeftWithPoints_DoesNotReuseColorOfExistingPoints()
    {
        Player alex = _state.AddPlayer("Alex");
        Player maria = _state.AddPlayer("Maria");
        _state.AddPoint(alex.Id, 0.1f, 0.1f);
        _state.RemovePlayer(alex.Id);

        Player ivan = _state.AddPlayer("Ivan");

        Assert.AreNotEqual(alex.Color, ivan.Color);
        Assert.AreNotEqual(maria.Color, ivan.Color);
    }

    [TestMethod]
    public void AddPlayer_BlankName_Throws()
    {
        Assert.ThrowsExactly<ArgumentException>(() => _state.AddPlayer("   "));
    }

    [TestMethod]
    public void AddPlayer_Name_IsTrimmed()
    {
        Player player = _state.AddPlayer("  Alex  ");

        Assert.AreEqual("Alex", player.Name);
    }
    

    [TestMethod]
    public void AddPoint_PlayerColorIsPreservedWhenPointsAreAdded()
    {
        Player alex = _state.AddPlayer("Alex");

        GamePoint? first = _state.AddPoint(alex.Id, 0.1f, 0.2f);
        _state.AddPlayer("Maria");
        GamePoint? second = _state.AddPoint(alex.Id, 0.3f, 0.4f);

        Assert.IsNotNull(first);
        Assert.IsNotNull(second);
        Assert.AreEqual(alex.Color, first.Color);
        Assert.AreEqual(alex.Color, second.Color);

        Player inState = _state.GetSnapshot().Players.Single(p => p.Id == alex.Id);
        Assert.AreEqual(alex.Color, inState.Color);
    }

    [TestMethod]
    public void AddPoint_PointBelongsToPlayerWhoPlacedIt()
    {
        Player alex = _state.AddPlayer("Alex");
        Player maria = _state.AddPlayer("Maria");

        GamePoint? alexPoint = _state.AddPoint(alex.Id, 0.25f, 0.40f);
        GamePoint? mariaPoint = _state.AddPoint(maria.Id, 0.65f, 0.20f);

        Assert.IsNotNull(alexPoint);
        Assert.IsNotNull(mariaPoint);
        Assert.AreEqual(alex.Id, alexPoint.PlayerId);
        Assert.AreEqual(maria.Id, mariaPoint.PlayerId);
        Assert.AreEqual(0.25f, alexPoint.X);
        Assert.AreEqual(0.40f, alexPoint.Y);
        Assert.AreEqual(alex.Color, alexPoint.Color);
        Assert.AreEqual(maria.Color, mariaPoint.Color);

        GameSnapshot snapshot = _state.GetSnapshot();
        Assert.AreEqual(2, snapshot.Points.Count);
        Assert.AreEqual(alex.Id, snapshot.Points[0].PlayerId);
        Assert.AreEqual(maria.Id, snapshot.Points[1].PlayerId);
    }

    [TestMethod]
    public void AddPoint_UnknownPlayer_ReturnsNullAndAddsNothing()
    {
        _state.AddPlayer("Alex");

        GamePoint? point = _state.AddPoint("no-such-player", 0.5f, 0.5f);

        Assert.IsNull(point);
        Assert.AreEqual(0, _state.PointCount);
    }

    [TestMethod]
    [DataRow(float.NaN, 0.5f)]
    [DataRow(0.5f, float.NaN)]
    [DataRow(float.PositiveInfinity, 0.5f)]
    [DataRow(0.5f, float.NegativeInfinity)]
    [DataRow(-0.01f, 0.5f)]
    [DataRow(0.5f, -0.01f)]
    [DataRow(1.01f, 0.5f)]
    [DataRow(0.5f, 1.01f)]
    public void AddPoint_InvalidCoordinates_ReturnsNull(float x, float y)
    {
        Player alex = _state.AddPlayer("Alex");

        GamePoint? point = _state.AddPoint(alex.Id, x, y);

        Assert.IsNull(point);
        Assert.AreEqual(0, _state.PointCount);
    }

    [TestMethod]
    [DataRow(0f, 0f)]
    [DataRow(1f, 1f)]
    public void AddPoint_BoundaryCoordinates_AreAccepted(float x, float y)
    {
        Player alex = _state.AddPlayer("Alex");

        Assert.IsNotNull(_state.AddPoint(alex.Id, x, y));
    }
    

    [TestMethod]
    public void RemovePlayer_RemovesPlayerFromActiveList()
    {
        Player alex = _state.AddPlayer("Alex");
        Player maria = _state.AddPlayer("Maria");

        bool removed = _state.RemovePlayer(alex.Id);

        Assert.IsTrue(removed);
        GameSnapshot snapshot = _state.GetSnapshot();
        Assert.AreEqual(1, snapshot.Players.Count);
        Assert.AreEqual(maria.Id, snapshot.Players[0].Id);
    }

    [TestMethod]
    public void RemovePlayer_UnknownId_ReturnsFalseAndKeepsState()
    {
        Player alex = _state.AddPlayer("Alex");
        _state.AddPoint(alex.Id, 0.5f, 0.5f);

        bool removed = _state.RemovePlayer("no-such-player");

        Assert.IsFalse(removed);
        Assert.AreEqual(1, _state.PlayerCount);
        Assert.AreEqual(1, _state.PointCount);
    }

    [TestMethod]
    public void RemovePlayer_PointsOfRemovedPlayerStayOnField()
    {
        Player alex = _state.AddPlayer("Alex");
        Player maria = _state.AddPlayer("Maria");
        _state.AddPoint(alex.Id, 0.25f, 0.40f);
        _state.AddPoint(maria.Id, 0.65f, 0.20f);

        _state.RemovePlayer(alex.Id);

        GameSnapshot snapshot = _state.GetSnapshot();
        Assert.AreEqual(2, snapshot.Points.Count);
        Assert.IsTrue(snapshot.Points.Any(p => p.PlayerId == alex.Id));
        Assert.IsTrue(snapshot.Points.Any(p => p.PlayerId == maria.Id));
    }

    [TestMethod]
    public void RemovePlayer_PointsOfRemovedPlayerKeepTheirColor()
    {
        Player alex = _state.AddPlayer("Alex");
        _state.AddPlayer("Maria");
        _state.AddPoint(alex.Id, 0.25f, 0.40f);

        _state.RemovePlayer(alex.Id);

        GamePoint point = _state.GetSnapshot().Points.Single();
        Assert.AreEqual(alex.Id, point.PlayerId);
        Assert.AreEqual(alex.Color, point.Color);
    }

    [TestMethod]
    public void RemovePlayer_WhileOthersConnected_AllPointsRemain()
    {
        Player alex = _state.AddPlayer("Alex");
        Player maria = _state.AddPlayer("Maria");
        Player ivan = _state.AddPlayer("Ivan");

        _state.AddPoint(alex.Id, 0.1f, 0.1f);
        _state.AddPoint(maria.Id, 0.2f, 0.2f);
        _state.AddPoint(ivan.Id, 0.3f, 0.3f);

        _state.RemovePlayer(alex.Id);
        Assert.AreEqual(3, _state.PointCount);

        _state.RemovePlayer(maria.Id);
        Assert.AreEqual(3, _state.PointCount);
        Assert.AreEqual(1, _state.PlayerCount);
    }

    [TestMethod]
    public void NewPlayer_AfterOtherPlayerLeft_ReceivesAllSavedPoints()
    {
        Player alex = _state.AddPlayer("Alex");
        Player maria = _state.AddPlayer("Maria");
        _state.AddPoint(alex.Id, 0.25f, 0.40f);
        _state.AddPoint(maria.Id, 0.65f, 0.20f);
        _state.RemovePlayer(alex.Id);

        _state.AddPlayer("Ivan");

        GameSnapshot snapshot = _state.GetSnapshot();
        Assert.AreEqual(2, snapshot.Players.Count);
        Assert.AreEqual(2, snapshot.Points.Count);
    }
    
    [TestMethod]
    public void RemovePlayer_LastPlayer_ClearsAllPoints()
    {
        Player alex = _state.AddPlayer("Alex");
        Player maria = _state.AddPlayer("Maria");
        for (int i = 0; i < 10; i++)
            _state.AddPoint(i % 2 == 0 ? alex.Id : maria.Id, i / 10f, 0.5f);

        _state.RemovePlayer(alex.Id);
        Assert.AreEqual(10, _state.PointCount);

        _state.RemovePlayer(maria.Id);

        Assert.AreEqual(0, _state.PlayerCount);
        Assert.AreEqual(0, _state.PointCount);
    }

    [TestMethod]
    public void NewSession_AfterLastPlayerLeft_StartsEmptyWithColorsReset()
    {
        Player alex = _state.AddPlayer("Alex");
        Player maria = _state.AddPlayer("Maria");
        _state.AddPoint(alex.Id, 0.1f, 0.1f);
        _state.AddPoint(maria.Id, 0.2f, 0.2f);
        _state.RemovePlayer(alex.Id);
        _state.RemovePlayer(maria.Id);

        Player ivan = _state.AddPlayer("Ivan");

        GameSnapshot snapshot = _state.GetSnapshot();
        Assert.AreEqual(1, snapshot.Players.Count);
        Assert.AreEqual(0, snapshot.Points.Count);
        Assert.AreEqual(GameState.Palette[0], ivan.Color); // цвета назначаются заново
    }

    [TestMethod]
    public void NewGameState_IsEmpty()
    {
        GameSnapshot snapshot = new GameState().GetSnapshot();

        Assert.AreEqual(0, snapshot.Players.Count);
        Assert.AreEqual(0, snapshot.Points.Count);
    }

    [TestMethod]
    public void NewSession_PointFromRemovedPlayerCannotBeAdded()
    {
        Player alex = _state.AddPlayer("Alex");
        _state.RemovePlayer(alex.Id);
        _state.AddPlayer("Maria");

        GamePoint? point = _state.AddPoint(alex.Id, 0.5f, 0.5f);

        Assert.IsNull(point);
        Assert.AreEqual(0, _state.PointCount);
    }

    [TestMethod]
    public void GetSnapshot_ReturnsIndependentCopies()
    {
        Player alex = _state.AddPlayer("Alex");
        _state.AddPoint(alex.Id, 0.5f, 0.5f);

        GameSnapshot snapshot = _state.GetSnapshot();
        snapshot.Players[0].Color = "#000000";
        snapshot.Points[0].Color = "#000000";
        snapshot.Points.Clear();

        GameSnapshot fresh = _state.GetSnapshot();
        Assert.AreEqual(alex.Color, fresh.Players[0].Color);
        Assert.AreEqual(1, fresh.Points.Count);
        Assert.AreEqual(alex.Color, fresh.Points[0].Color);
    }
}
