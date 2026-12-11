using LegendsViewer.Backend.Legends.Events;
using LegendsViewer.Backend.Legends.Enums;
using LegendsViewer.Backend.Legends.Interfaces;
using LegendsViewer.Backend.Legends.Parser;
using LegendsViewer.Backend.Legends.WorldObjects;
using Moq;

namespace LegendsViewer.Backend.Tests.Legends.Events;

[TestClass]
public class TacticalSituationTests
{
    private Mock<IWorld> _mockWorld = null!;
    private HistoricalFigure _attackerTactician = null!;
    private HistoricalFigure _defenderTactician = null!;
    private Site _site = null!;

    [TestInitialize]
    public void Setup()
    {
        _mockWorld = new Mock<IWorld>();
        _mockWorld.Setup(w => w.ParsingErrors).Returns(new ParsingErrors());

        _attackerTactician = new HistoricalFigure
        {
            Id = 1,
            Name = "Tactical Commander Alpha",
            Icon = "person"
        };

        _defenderTactician = new HistoricalFigure
        {
            Id = 2,
            Name = "Tactical Commander Beta",
            Icon = "person"
        };

        _site = new Site([], _mockWorld.Object)
        {
            Id = 1,
            Name = "Battlefield",
            Type = "HILL"
        };

        _mockWorld.Setup(w => w.GetHistoricalFigure(1)).Returns(_attackerTactician);
        _mockWorld.Setup(w => w.GetHistoricalFigure(2)).Returns(_defenderTactician);
        _mockWorld.Setup(w => w.GetSite(1)).Returns(_site);
    }

    [TestMethod]
    public void Constructor_WithValidProperties_ParsesCorrectly()
    {
        // Arrange
        var properties = new List<Property>
        {
            new Property { Name = "a_tactician_hfid", Value = "1" },
            new Property { Name = "d_tactician_hfid", Value = "2" },
            new Property { Name = "a_tactics_roll", Value = "85" },
            new Property { Name = "d_tactics_roll", Value = "45" },
            new Property { Name = "situation", Value = "a strongly favored" },
            new Property { Name = "site_id", Value = "1" }
        };

        // Act
        var evt = new TacticalSituation(properties, _mockWorld.Object);

        // Assert
        Assert.IsNotNull(evt);
        Assert.AreEqual(_attackerTactician, evt.AttackerTactician);
        Assert.AreEqual(_defenderTactician, evt.DefenderTactician);
        Assert.AreEqual(85, evt.AttackerTacticsRoll);
        Assert.AreEqual(TacticalSituationType.AttackersStronglyFavored, evt.Situation);
    }

    [TestMethod]
    public void Print_WithBothTacticians_ReturnsOutmaneuveredString()
    {
        // Arrange
        var properties = new List<Property>
        {
            new Property { Name = "a_tactician_hfid", Value = "1" },
            new Property { Name = "d_tactician_hfid", Value = "2" },
            new Property { Name = "a_tactics_roll", Value = "85" },
            new Property { Name = "d_tactics_roll", Value = "45" },
            new Property { Name = "situation", Value = "a strongly favored" },
            new Property { Name = "site_id", Value = "1" }
        };

        // Act
        var evt = new TacticalSituation(properties, _mockWorld.Object);
        var result = evt.Print(link: true);

        // Assert
        StringAssert.Contains(result, "outmaneuvered");
        StringAssert.Contains(result, "[85]");
        StringAssert.Contains(result, "[45]");
        Assert.IsTrue(result.Contains("Battlefield"));
    }

    [TestMethod]
    public void SharedBattleEventsIncludeNestedTacticsExactlyOnce()
    {
        var world = _mockWorld.Object;
        LegendsViewer.Backend.Legends.WorldObject battle = new LegendsViewer.Backend.Legends.EventCollections.Battle([], world);
        var child = new LegendsViewer.Backend.Legends.EventCollections.Battle([], world);
        var tactics = new TacticalSituation([], world)
        {
            Id = 10, Type = "tactical situation", AttackerTactician = _attackerTactician,
            DefenderTactician = _defenderTactician, AttackerTacticsRoll = 85, DefenderTacticsRoll = 45
        };
        var engagement = new FieldBattle([], world) { Id = 11, Type = "field battle" };
        child.Events.AddRange([tactics, engagement]);
        battle.EventCollections.Add(child);
        battle.Events.Add(tactics);
        Assert.AreEqual(2, battle.EventCount);
        Assert.AreEqual(2, battle.DisplayEvents.Count);
        StringAssert.Contains(battle.DisplayEvents.OfType<TacticalSituation>().Single().Print(true, battle), "outmaneuvered");
        StringAssert.Contains(battle.DisplayEvents.OfType<TacticalSituation>().Single().Print(true, battle), "[85]");
    }

    [TestMethod]
    public void BattleCommandEventsKeepTiesAndMissingRollsDistinct()
    {
        var world = _mockWorld.Object;
        var battle = new LegendsViewer.Backend.Legends.EventCollections.Battle([], world);
        var tie = new TacticalSituation([], world)
        {
            Id = 2, Year = 6, AttackerTacticsRoll = 0, DefenderTacticsRoll = 0
        };
        var incomplete = new TacticalSituation([], world) { Id = 1, Year = 5, DefenderTacticsRoll = 10 };
        battle.Events.AddRange([tie, incomplete, tie]);
        var rows = battle.CommandEvents;
        Assert.AreEqual(2, rows.Count);
        StringAssert.Contains(rows[0].Title!, "faced");
        Assert.IsFalse(rows[0].Title!.Contains("[0]"));
        StringAssert.Contains(rows[1].Title!, "tied on tactics");
    }

    [TestMethod]
    public void CommandTimelineDistinguishesGeneralsFromTheWinningTactician()
    {
        var world = _mockWorld.Object;
        var battle = new LegendsViewer.Backend.Legends.EventCollections.Battle([], world);
        var engagement = new FieldBattle([], world) { Id = 1, AttackerGeneral = _attackerTactician };
        var tactics = new TacticalSituation([], world)
        {
            Id = 2, AttackerTactician = _attackerTactician, DefenderTactician = _defenderTactician,
            AttackerTacticsRoll = 39, DefenderTacticsRoll = 61, Situation = TacticalSituationType.DefendersStronglyFavored
        };
        battle.Events.AddRange([engagement, tactics]);
        var rows = battle.CommandEvents;
        StringAssert.Contains(rows[0].Title!, "Defending commander: Unknown commander");
        string title = rows[1].Title!;
        Assert.IsTrue(title.IndexOf("Commander Beta", StringComparison.Ordinal) < title.IndexOf("outmaneuvered", StringComparison.Ordinal));
        StringAssert.Contains(title, "(defending) [61] outmaneuvered");
        StringAssert.Contains(title, "(attacking) [39]");
        StringAssert.Contains(rows[1].Subtitle!, "Strong positional advantage for the defenders");
    }
}
