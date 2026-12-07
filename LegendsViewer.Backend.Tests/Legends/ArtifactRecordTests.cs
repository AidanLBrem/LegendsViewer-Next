using LegendsViewer.Backend.Legends;
using LegendsViewer.Backend.Legends.Enums;
using LegendsViewer.Backend.Legends.Events;
using LegendsViewer.Backend.Legends.Various;
using LegendsViewer.Backend.Legends.WorldObjects;

namespace LegendsViewer.Backend.Tests.Legends;

[TestClass]
public class ArtifactRecordTests
{
    [TestMethod]
    public void CountsUniqueOwnersAndOnlyExplicitForcibleAcquirers()
    {
        using World world = new();
        Artifact artifact = new([], world) { Id = 1, Type = "Weapon" };
        HistoricalFigure first = new([], world) { Id = 2 };
        HistoricalFigure thief = new([], world) { Id = 3 };
        HistoricalFigure captor = new([], world) { Id = 4 };
        HistoricalFigure heir = new([], world) { Id = 5 };
        var theft = new ItemStolen([], world) { Id = 12, Artifact = artifact, Thief = captor, Circumstance = Circumstance.DefeatedHf };
        artifact.Events.AddRange([
            new ArtifactPossessed([], world) { Id = 10, Artifact = artifact, HistoricalFigure = first },
            new ItemStolen([], world) { Id = 11, Artifact = artifact, Thief = thief },
            theft, theft,
            new ItemStolen([], world) { Id = 13, Artifact = artifact, Thief = captor, Circumstance = Circumstance.MurderedHf },
            new ArtifactPossessed([], world) { Id = 14, Artifact = artifact, HistoricalFigure = heir, FormerHolder = captor, Circumstance = Circumstance.HfIsDead },
            new HfDied([], world) { Id = 15, ShooterArtifact = artifact },
            new HfDied([], world) { Id = 16, Artifact = artifact, ShooterArtifact = artifact }
        ]);
        var counts = WorldRecordsCalculator.CountArtifactRecords(artifact);
        Assert.AreEqual(4, counts.Owners);
        Assert.AreEqual(3, counts.Thefts);
        Assert.AreEqual(1, counts.HostileOwners);
        Assert.AreEqual(2, counts.Kills);
    }
}
