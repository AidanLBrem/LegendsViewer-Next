using LegendsViewer.Backend.Legends;
using LegendsViewer.Backend.Legends.Events;
using LegendsViewer.Backend.Legends.Parser;
using LegendsViewer.Backend.Legends.Various;
using LegendsViewer.Backend.Legends.WorldObjects;

namespace LegendsViewer.Backend.Tests.Legends;

[TestClass]
public class CreatureStatsImportTests
{
    [TestMethod]
    public void RecordLabelUsesGeneratedDescriptionAndHidesDefaultCaste()
    {
        var race = new CreatureInfo("FORGOTTEN_BEAST_14") { NameSingular = "Forgotten Beast" };
        Assert.AreEqual("Forgotten Beast", race.RecordLabel("Default"));
        CreatureStatsImport.Apply("""
        {"schema_version":1,"creatures":[{"creature_id":"FORGOTTEN_BEAST_14","castes":[
        {"caste_id":"DEFAULT","adult_body_size":100000,"native_army_strength":2000,
         "description":"A gigantic feathered serpent."}]}]}
        """, new[] { race });
        Assert.AreEqual("Forgotten Beast — A gigantic feathered serpent.", race.RecordLabel("Default"));
        Assert.AreEqual("Dwarf · Female", new CreatureInfo("DWARF") { NameSingular = "Dwarf" }.RecordLabel("Female"));
    }

    [DataTestMethod]
    [DataRow("FORGOTTEN_BEAST_14")]
    [DataRow("TITAN_12")]
    [DataRow("DEMON_7")]
    [DataRow("DRAGON")]
    [DataRow("DWARF")]
    public void FigureAndGeneralKillRecordsExposeDescriptions(string raceId)
    {
        using World world = new();
        var race = new CreatureInfo(raceId) { Description = "Species description." };
        var figure = new HistoricalFigure([
            new Property { Name = "description", Value = "Individual description." },
            new Property { Name = "physical_description", Value = "Individual appearance." },
            new Property { Name = "personality_description", Value = "Individual personality." },
            new Property { Name = "appearance_description", Value = " Individual appearance. " }
        ], world) { Id = 1, Race = race, Caste = "Female" };
        world.HistoricalFigures.Add(figure);
        figure.NotableKills.Add(new HfDied([], world) { Id = 1 });
        Assert.AreEqual(4, figure.Descriptions.Count);

        // Descriptions must resolve after parsing, when sidecar data arrives.
        race.CasteStats["MALE"] = new("MALE", 100000, 1000, "Wrong caste.");
        race.CasteStats["FEMALE"] = new("FEMALE", 200000, 2000, "Correct caste.");
        Assert.AreEqual(5, figure.Descriptions.Count);
        Assert.IsTrue(figure.Descriptions.Any(d => d.Text == "Correct caste."));
        Assert.IsFalse(figure.Descriptions.Any(d => d.Text == "Wrong caste."));

        var records = WorldRecordsCalculator.Calculate(world);
        var entries = records.Categories.SelectMany(c => c.Cards).SelectMany(c => c.Entries)
            .Where(e => e.ObjectType == "hf" && e.Id == figure.Id).ToList();
        Assert.IsTrue(entries.Count > 1);
        foreach (var entry in entries)
            CollectionAssert.AreEqual(figure.Descriptions, entry.Descriptions);
    }

    [TestMethod]
    public void MissingDescriptionsRemainEmpty()
    {
        using World world = new();
        var figure = new HistoricalFigure([], world) { Race = new CreatureInfo("TITAN_2") };
        Assert.AreEqual(0, figure.Descriptions.Count);
    }

    [TestMethod]
    public void ImportsGeneratedCreatureAndPreservesCasteDifferences()
    {
        var race = new CreatureInfo("FORGOTTEN_BEAST_14");
        var otherWorld = new CreatureInfo("FORGOTTEN_BEAST_14");
        string json = """
        {"schema_version":1,"creatures":[{"creature_id":"FORGOTTEN_BEAST_14","castes":[
        {"caste_id":"MALE","adult_body_size":100000,"native_army_strength":2000},
        {"caste_id":"FEMALE","adult_body_size":200000,"native_army_strength":4000}]}]}
        """;
        Assert.AreEqual(1, CreatureStatsImport.Apply(json, new[] { race }));
        Assert.AreEqual(150000, race.AdultBodySize!.Value);
        Assert.AreEqual(4000, race.NativeForCaste("female")!.Value);
        Assert.AreEqual(100000, race.SizeForCaste("MALE")!.Value);
        Assert.IsNull(race.NativeCombatRating);
        Assert.IsNull(otherWorld.AdultBodySize);
        Assert.IsNull(otherWorld.NativeForCaste("male"));
    }
}
