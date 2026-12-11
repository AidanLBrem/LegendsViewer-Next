using LegendsViewer.Backend.Legends;
using System.Text;

namespace LegendsViewer.Backend.Tests;

[TestClass]
public class LegendsParserTests
{
    [TestMethod]
    public async Task ImportsSupplementOnlyTacticsBeforeResolvingBattleReferences()
    {
        Encoding.RegisterProvider(CodePagesEncodingProvider.Instance);
        var directory = Directory.CreateTempSubdirectory();
        try
        {
            string xml = Path.Combine(directory.FullName, "base.xml");
            string plus = Path.Combine(directory.FullName, "plus.xml");
            File.WriteAllText(xml, """
                <df_world><historical_events>
                <historical_event><id>1</id><year>1</year><type>tactical situation</type></historical_event>
                <historical_event><id>3</id><year>1</year><type>tactical situation</type></historical_event>
                </historical_events><historical_event_collections>
                <historical_event_collection><id>1</id><type>battle</type><name>test battle</name><event>1</event><event>3</event></historical_event_collection>
                </historical_event_collections></df_world>
                """);
            File.WriteAllText(plus, """
                <df_world><historical_events>
                <historical_event><id>2</id><year>1</year><type>tactical situation</type><a_tactics_roll>85</a_tactics_roll><d_tactics_roll>45</d_tactics_roll></historical_event>
                <historical_event><id>4</id><year>1</year><type>tactical situation</type></historical_event>
                </historical_events><historical_event_collections>
                <historical_event_collection><id>1</id><type>battle</type><event>2</event><event>4</event><event>3</event></historical_event_collection>
                </historical_event_collections></df_world>
                """);
            using var world = new World();
            var parser = new LegendsViewer.Backend.Legends.Parser.XmlParser(world, xml, plus);
            await parser.ParseAsync();
            CollectionAssert.AreEqual(new[] { 1, 2, 3, 4 }, world.Events.Select(e => e.Id).ToArray());
            var battle = world.Battles.Single();
            CollectionAssert.AreEqual(new[] { 1, 2, 3, 4 }, battle.DisplayEvents.Select(e => e.Id).ToArray());
            Assert.AreEqual(4, battle.EventCount);
            StringAssert.Contains(world.GetEvent(2)!.Print(true, battle), "outmaneuvered");
        }
        finally { directory.Delete(true); }
    }

    [TestMethod]
    public async Task LoadsEthicsForMatchingExportAndEntity()
    {
        Encoding.RegisterProvider(CodePagesEncodingProvider.Instance);
        var directory = Directory.CreateTempSubdirectory();
        try
        {
            var xml = Path.Combine(directory.FullName, "world-00005-01-01-legends.xml");
            File.Copy(Path.Combine(AppContext.BaseDirectory, "TestData", "Xah_Atho-00005-01-01-legends.xml"), xml);
            File.WriteAllText(Path.Combine(directory.FullName, "world-00005-01-01-civ-ethics.tsv"),
                "entity_id\tethic\tresponse\n0\tSLAVERY\tPUNISH_EXILE\n");
            using var world = new World();
            await world.ParseAsync(xml, null, null, null, null);
            Assert.AreEqual("PUNISH_EXILE", world.GetEntity(0)!.ExportedEthics["SLAVERY"]);
            Assert.AreEqual(0, world.GetEntity(1)!.ExportedEthics.Count);
        }
        finally
        {
            directory.Delete(true);
        }
    }

    [TestMethod]
    public async Task Test_ParseLegendsXmlFile_Success()
    {
        // Arrange
        Encoding.RegisterProvider(CodePagesEncodingProvider.Instance);
        var world = new World();
        var legendsPath = Path.Combine(AppContext.BaseDirectory, "TestData", "Xah_Atho-00005-01-01-legends.xml");

        // Act
        await world.ParseAsync(legendsPath, null, null, null, null);

        // Assert
        Assert.AreEqual(17, world.Entities.Count, $"Expected 17 entities, but got {world.Entities.Count}");
        Assert.AreEqual(97, world.HistoricalFigures.Count, $"Expected 97 historical figures, but got {world.HistoricalFigures.Count}");
        Assert.AreEqual(20, world.Regions.Count, $"Expected 20 regions, but got {world.Regions.Count}");
        Assert.AreEqual(20, world.UndergroundRegions.Count, $"Expected 20 underground regions, but got {world.UndergroundRegions.Count}");

        Assert.AreEqual(18, world.Sites.Count, $"Expected 18 sites, but got {world.Sites.Count}");
        Assert.AreEqual(2, world.Structures.Count, $"Expected 2 structures, but got {world.Structures.Count}");
        Assert.AreEqual(0, world.WorldConstructions.Count, $"Expected 0 world constructions, but got {world.WorldConstructions.Count}");

        Assert.AreEqual(1, world.Artifacts.Count, $"Expected 1 artifact, but got {world.Artifacts.Count}");
        Assert.AreEqual(10, world.DanceForms.Count, $"Expected 10 dance forms, but got {world.DanceForms.Count}");
        Assert.AreEqual(7, world.MusicalForms.Count, $"Expected 7 musical forms, but got {world.MusicalForms.Count}");
        Assert.AreEqual(7, world.PoeticForms.Count, $"Expected 7 poetic forms, but got {world.PoeticForms.Count}");
        Assert.AreEqual(0, world.WrittenContents.Count, $"Expected 0 written contents, but got {world.WrittenContents.Count}");

        Assert.AreEqual(7, world.BeastAttacks.Count, $"Expected 7 beast attacks, but got {world.BeastAttacks.Count}");
        Assert.AreEqual(3, world.Thefts.Count, $"Expected 3 thefts, but got {world.Thefts.Count}");

        Assert.AreEqual(1, world.Performances.Count, $"Expected 1 performance, but got {world.Performances.Count}");
        Assert.AreEqual(2, world.Journeys.Count, $"Expected 2 journeys, but got {world.Journeys.Count}");
        Assert.AreEqual(2, world.Occasions.Count, $"Expected 2 occasions, but got {world.Occasions.Count}");

        // XML Plus Content
        Assert.AreEqual(0, world.Landmasses.Count, $"Expected 0 landmasses, but got {world.Landmasses.Count}");
        Assert.AreEqual(0, world.Rivers.Count, $"Expected 0 rivers, but got {world.Rivers.Count}");
        Assert.AreEqual(0, world.MountainPeaks.Count, $"Expected 0 mountain peaks, but got {world.MountainPeaks.Count}");
    }

    [TestMethod]
    public async Task Test_ParseLegendsXmlAndXmlPlusFile_Success()
    {
        // Arrange
        Encoding.RegisterProvider(CodePagesEncodingProvider.Instance);
        var world = new World();
        var legendsPath = Path.Combine(AppContext.BaseDirectory, "TestData", "Xah_Atho-00005-01-01-legends.xml");
        var legendsPlusPath = Path.Combine(AppContext.BaseDirectory, "TestData", "Xah_Atho-00005-01-01-legends_plus.xml");

        // Act
        await world.ParseAsync(legendsPath, legendsPlusPath, null, null, null);

        // Assert
        Assert.AreEqual(17, world.Entities.Count, $"Expected 17 entities, but got {world.Entities.Count}");
        Assert.AreEqual(97, world.HistoricalFigures.Count, $"Expected 97 historical figures, but got {world.HistoricalFigures.Count}");
        Assert.AreEqual(20, world.Regions.Count, $"Expected 20 regions, but got {world.Regions.Count}");
        Assert.AreEqual(20, world.UndergroundRegions.Count, $"Expected 20 underground regions, but got {world.UndergroundRegions.Count}");

        Assert.AreEqual(18, world.Sites.Count, $"Expected 18 sites, but got {world.Sites.Count}");
        Assert.AreEqual(2, world.Structures.Count, $"Expected 2 structures, but got {world.Structures.Count}");
        Assert.AreEqual(0, world.WorldConstructions.Count, $"Expected 0 world constructions, but got {world.WorldConstructions.Count}");

        Assert.AreEqual(1, world.Artifacts.Count, $"Expected 1 artifact, but got {world.Artifacts.Count}");
        Assert.AreEqual(10, world.DanceForms.Count, $"Expected 10 dance forms, but got {world.DanceForms.Count}");
        Assert.AreEqual(7, world.MusicalForms.Count, $"Expected 7 musical forms, but got {world.MusicalForms.Count}");
        Assert.AreEqual(7, world.PoeticForms.Count, $"Expected 7 poetic forms, but got {world.PoeticForms.Count}");
        Assert.AreEqual(0, world.WrittenContents.Count, $"Expected 0 written contents, but got {world.WrittenContents.Count}");

        Assert.AreEqual(7, world.BeastAttacks.Count, $"Expected 7 beast attacks, but got {world.BeastAttacks.Count}");
        Assert.AreEqual(3, world.Thefts.Count, $"Expected 3 thefts, but got {world.Thefts.Count}");

        Assert.AreEqual(1, world.Performances.Count, $"Expected 1 performance, but got {world.Performances.Count}");
        Assert.AreEqual(2, world.Journeys.Count, $"Expected 2 journeys, but got {world.Journeys.Count}");
        Assert.AreEqual(2, world.Occasions.Count, $"Expected 2 occasions, but got {world.Occasions.Count}");

        // XML Plus Content
        Assert.AreEqual(2, world.Landmasses.Count, $"Expected 2 landmasses, but got {world.Landmasses.Count}");
        Assert.AreEqual(50, world.Rivers.Count, $"Expected 50 rivers, but got {world.Rivers.Count}");
        Assert.AreEqual(2, world.MountainPeaks.Count, $"Expected 2 mountain peaks, but got {world.MountainPeaks.Count}");
    }

    [TestMethod]
    public async Task Test_WorldRecordsCalculator_Success()
    {
        // Arrange
        Encoding.RegisterProvider(CodePagesEncodingProvider.Instance);
        var world = new World();
        var legendsPath = Path.Combine(AppContext.BaseDirectory, "TestData", "Xah_Atho-00005-01-01-legends.xml");
        var legendsPlusPath = Path.Combine(AppContext.BaseDirectory, "TestData", "Xah_Atho-00005-01-01-legends_plus.xml");
        await world.ParseAsync(legendsPath, legendsPlusPath, null, null, null);

        // Act
        var records = world.GetOrComputeWorldRecords();

        // Assert
        Assert.IsNotNull(records, "World records should not be null");
        Assert.AreEqual(6, records.Categories.Count, "Expected 6 record categories");
        Assert.IsNotNull(records.Highlights, "Highlights should not be null");
    }
}