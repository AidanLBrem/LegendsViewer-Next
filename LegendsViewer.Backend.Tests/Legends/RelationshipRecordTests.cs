using LegendsViewer.Backend.Legends;
using LegendsViewer.Backend.Legends.Enums;
using LegendsViewer.Backend.Legends.Events;
using LegendsViewer.Backend.Legends.Parser;
using LegendsViewer.Backend.Legends.Various;
using LegendsViewer.Backend.Legends.WorldLinks;
using LegendsViewer.Backend.Legends.WorldObjects;

namespace LegendsViewer.Backend.Tests.Legends;

[TestClass]
public class RelationshipRecordTests
{
    [TestMethod]
    public void FamilyAndFriendsCountDistinctRecordedFigures()
    {
        using World world = new();
        HistoricalFigure parent = new([], world) { Id = 1 };
        HistoricalFigure child = new([], world) { Id = 2 };
        HistoricalFigure otherChild = new([], world) { Id = 3 };
        HistoricalFigure formerSpouse = new([], world) { Id = 4 };
        HistoricalFigure spouse = new([], world) { Id = 5 };
        HistoricalFigure friend = new([], world) { Id = 6 };
        HistoricalFigure rival = new([], world) { Id = 7 };
        HistoricalFigure oldSpouse = new([], world) { Id = 8 };
        HistoricalFigure profileFriend = new([], world) { Id = 9 };
        world.HistoricalFigures.AddRange([parent, child, otherChild, formerSpouse, spouse, friend, rival, oldSpouse, profileFriend]);

        parent.RelatedHistoricalFigures.AddRange([
            new(child, HistoricalFigureLinkType.Child),
            new(child, HistoricalFigureLinkType.Child),
            new(spouse, HistoricalFigureLinkType.Spouse),
            new(spouse, HistoricalFigureLinkType.DeceasedSpouse),
            new(rival, HistoricalFigureLinkType.Lover)
        ]);
        child.RelatedHistoricalFigures.Add(new(parent, HistoricalFigureLinkType.Father));
        otherChild.RelatedHistoricalFigures.Add(new(parent, HistoricalFigureLinkType.Father));
        formerSpouse.RelatedHistoricalFigures.Add(new(parent, HistoricalFigureLinkType.ExSpouse));
        world.Events.Add(new AddHfhfLink([], world)
        {
            HistoricalFigure = parent, HistoricalFigureTarget = oldSpouse,
            LinkType = HistoricalFigureLinkType.Spouse
        });
        parent.VagueRelationships.AddRange([
            new([]) { HfId = friend.Id, Type = VagueRelationshipType.ChildhoodFriend },
            new([]) { HfId = friend.Id, Type = VagueRelationshipType.WarBuddy },
            new([]) { HfId = rival.Id, Type = VagueRelationshipType.Grudge },
            new([]) { HfId = 999, Type = VagueRelationshipType.WarBuddy }
        ]);
        parent.RelationshipProfiles.Add(new([], RelationShipProfileType.Historical)
        {
            HistoricalFigureId = profileFriend.Id,
            Reputations = [new(new Property()) { Type = ReputationType.Buddy, Strength = 10 }]
        });
        parent.RelationshipProfiles.Add(new([], RelationShipProfileType.Historical)
        {
            HistoricalFigureId = friend.Id,
            Reputations = [new(new Property()) { Type = ReputationType.Friendly, Strength = 10 }]
        });

        var cards = WorldRecordsCalculator.Calculate(world).Categories.Single(c => c.Id == "relationships").Cards;
        var family = world.GetFamilies().Values.Single();
        Assert.AreEqual(6, family.Summary.Size);
        Assert.AreEqual(parent.Id, family.Summary.Id);
        Assert.AreEqual(6d, cards.Single(c => c.Id == "largest_families").Entries.Single().NumericValue);
        Assert.AreEqual(2d, cards.Single(c => c.Id == "most_children").Entries.Single(e => e.Id == parent.Id).NumericValue);
        Assert.AreEqual(3d, cards.Single(c => c.Id == "most_spouses").Entries.Single(e => e.Id == parent.Id).NumericValue);
        var friends = cards.Single(c => c.Id == "most_friends").Entries;
        Assert.AreEqual(2d, friends.Single(e => e.Id == parent.Id).NumericValue);
        Assert.IsFalse(friends.Any(e => e.Id == rival.Id));
        Assert.AreEqual(1d, friends.Single(e => e.Id == friend.Id).NumericValue);
    }

    [TestMethod]
    public void RoyalFamiliesCountDistinctMonarchsAndExcludeLocalOfficeholders()
    {
        using World world = new();
        HistoricalFigure queen = new([], world) { Id = 8 };
        HistoricalFigure mayor = new([], world) { Id = 2 };
        world.HistoricalFigures.AddRange([queen, mayor]);
        mayor.RelatedHistoricalFigures.Add(new(queen, HistoricalFigureLinkType.Mother));
        queen.StartPositionAssignment(null, 1, 0, "queen");
        queen.StartPositionAssignment(null, 20, 0, "queen");
        mayor.StartPositionAssignment(null, 5, 0, "mayor");

        var family = world.GetFamilies(FamilyKind.Dynasty, FamilyInheritance.Matrilineal).Values.Single();
        Assert.AreEqual(queen.Id, family.Summary.Id);
        Assert.AreEqual(1, family.Summary.Monarchs);
        Assert.AreEqual(2, family.Summary.Officeholders);
        Assert.AreEqual(queen.Id, family.Members[0].Id);
        Assert.AreEqual(1, family.Members[0].Offices.Length);
    }

    [TestMethod]
    public void DynastiesDoNotAbsorbSpousesRelativesAndBloodlinesOverlap()
    {
        using World world = new();
        var people = Enumerable.Range(1, 8).Select(id => new HistoricalFigure([], world) { Id = id }).ToArray();
        world.HistoricalFigures.AddRange(people);
        void Link(int a, int b, HistoricalFigureLinkType type) =>
            people[a - 1].RelatedHistoricalFigures.Add(new(people[b - 1], type));
        Link(1, 2, HistoricalFigureLinkType.Child);
        Link(3, 4, HistoricalFigureLinkType.Child);
        Link(2, 4, HistoricalFigureLinkType.Spouse);
        Link(2, 5, HistoricalFigureLinkType.Child);
        Link(5, 4, HistoricalFigureLinkType.Mother);
        Link(4, 6, HistoricalFigureLinkType.ExSpouse);
        Link(6, 7, HistoricalFigureLinkType.Child);
        Link(8, 3, HistoricalFigureLinkType.Spouse);

        var bloodlines = world.GetFamilies(FamilyKind.Bloodline);
        CollectionAssert.AreEquivalent(new[] { 1, 2, 5 }, bloodlines[1].Members.Select(m => m.Id).ToArray());
        CollectionAssert.AreEquivalent(new[] { 3, 4, 5 }, bloodlines[3].Members.Select(m => m.Id).ToArray());
        var dynasties = world.GetFamilies(FamilyKind.Dynasty, FamilyInheritance.Bilateral);
        CollectionAssert.AreEquivalent(new[] { 1, 2, 4, 5 }, dynasties[1].Members.Select(m => m.Id).ToArray());
        Assert.AreEqual("Married in", dynasties[1].Members.Single(m => m.Id == 4).Relationship);
        Assert.AreEqual("Founder", dynasties[1].Members.Single(m => m.Id == 1).Relationship);
        CollectionAssert.AreEquivalent(new[] { 2, 3, 4, 5, 6, 8 }, dynasties[3].Members.Select(m => m.Id).ToArray());
        var extended = world.GetFamilies(FamilyKind.Extended);
        Assert.AreEqual(8, extended.Values.Single().Summary.Size);
    }

    [TestMethod]
    public void InheritanceFollowsParentalRoleAndDoesNotExcludeDaughtersOrSons()
    {
        using World world = new();
        var people = Enumerable.Range(1, 9).Select(id => new HistoricalFigure([], world) { Id = id }).ToArray();
        world.HistoricalFigures.AddRange(people);
        void Link(int a, int b, HistoricalFigureLinkType type) =>
            people[a - 1].RelatedHistoricalFigures.Add(new(people[b - 1], type));
        // 1 and 2 are parents of son 3 and daughter 4. Each child has children.
        Link(3, 1, HistoricalFigureLinkType.Father);
        Link(4, 1, HistoricalFigureLinkType.Father);
        Link(3, 2, HistoricalFigureLinkType.Mother);
        Link(4, 2, HistoricalFigureLinkType.Mother);
        Link(1, 2, HistoricalFigureLinkType.Spouse);
        Link(5, 3, HistoricalFigureLinkType.Father);
        Link(6, 4, HistoricalFigureLinkType.Mother);
        // Generic child links must not override an explicit mother link.
        Link(4, 6, HistoricalFigureLinkType.Child);
        people[3].Caste = "MALE";
        // Child-only link with a known parent caste; unknown role is bilateral only.
        people[2].Caste = "MALE";
        Link(3, 7, HistoricalFigureLinkType.Child);
        Link(3, 8, HistoricalFigureLinkType.Child);
        Link(8, 9, HistoricalFigureLinkType.Child);

        var paternal = world.GetFamilies();
        CollectionAssert.AreEquivalent(new[] { 1, 2, 3, 4, 5, 7, 8 },
            paternal[1].Members.Select(m => m.Id).ToArray());
        Assert.AreEqual("Married in", paternal[1].Members.Single(m => m.Id == 2).Relationship);
        var maternal = world.GetFamilies(FamilyKind.Dynasty, FamilyInheritance.Matrilineal);
        CollectionAssert.AreEquivalent(new[] { 1, 2, 3, 4, 6 },
            maternal[2].Members.Select(m => m.Id).ToArray());
        var bilateral = world.GetFamilies(FamilyKind.Bloodline);
        CollectionAssert.AreEquivalent(new[] { 1, 3, 4, 5, 6, 7, 8, 9 },
            bilateral[1].Members.Select(m => m.Id).ToArray());
        Assert.AreEqual(6, world.GetFamilies(FamilyKind.Bloodline, FamilyInheritance.Patrilineal)[1].Summary.Size);
        Assert.AreEqual(9, world.GetFamilies(FamilyKind.Extended).Values.Single().Summary.Size);
    }

    [DataTestMethod]
    [DataRow(false)]
    [DataRow(true)]
    public async Task FamilyRecordsMatchLoadedWorld(bool includeSupplement)
    {
        System.Text.Encoding.RegisterProvider(System.Text.CodePagesEncodingProvider.Instance);
        using World world = new();
        string path = Path.Combine(AppContext.BaseDirectory, "TestData", "Xah_Atho-00005-01-01-");
        await world.ParseAsync(path + "legends.xml", includeSupplement ? path + "legends_plus.xml" : null, null, null, null);
        var families = world.GetFamilies();
        Assert.IsTrue(families.Count > 0);
        var cards = WorldRecordsCalculator.Calculate(world).Categories.Single(c => c.Id == "relationships").Cards;
        var first = cards.Single(c => c.Id == "largest_families").Entries.First();
        Assert.AreEqual(families.Values.Max(f => f.Summary.Size), (int)first.NumericValue);
        Assert.AreEqual(families[first.Id].Members.Length, (int)first.NumericValue);
    }

    [TestMethod]
    public void MundaneKillRankingFiltersKillerNotVictimAndPreservesOverallRanking()
    {
        using World world = new();
        HistoricalFigure dwarf = new([], world) { Id = 1, Race = new CreatureInfo("dwarf") };
        HistoricalFigure dragon = new([], world) { Id = 2, Race = new CreatureInfo("DRAGON") };
        HistoricalFigure titan = new([], world) { Id = 3, Race = new CreatureInfo("TITAN_1") };
        HistoricalFigure demon = new([], world) { Id = 4, Race = new CreatureInfo("DEMON_1") };
        HistoricalFigure forgotten = new([], world) { Id = 5, Race = new CreatureInfo("FORGOTTEN_BEAST_1") };
        HistoricalFigure animalPerson = new([], world) { Id = 6, Race = new CreatureInfo("CRETACEOUS_QUETZALCOATLUS_MAN"), Caste = "FEMALE" };
        HistoricalFigure antman = new([], world) { Id = 7, Race = new CreatureInfo("ANTMAN") };
        HistoricalFigure elemental = new([], world) { Id = 8, Race = new CreatureInfo("BLIZZARD_MAN") };
        HistoricalFigure generated = new([], world) { Id = 9, Race = new CreatureInfo("DEMON_TEST_MAN") };
        HistoricalFigure animal = new([], world) { Id = 10, Race = new CreatureInfo("DOG") };
        HistoricalFigure merperson = new([], world) { Id = 11, Race = new CreatureInfo("MERPERSON") };
        world.HistoricalFigures.AddRange([dwarf, dragon, titan, demon, forgotten, animalPerson, antman, elemental, generated, animal, merperson]);
        dwarf.NotableKills.Add(new HfDied([], world) { Id = 1, HistoricalFigure = dragon, Slayer = dwarf });
        animalPerson.NotableKills.Add(new HfDied([], world) { Id = 4, HistoricalFigure = demon, Slayer = animalPerson });
        antman.NotableKills.Add(new HfDied([], world) { Id = 5, HistoricalFigure = titan, Slayer = antman });
        merperson.NotableKills.Add(new HfDied([], world) { Id = 6, HistoricalFigure = dragon, Slayer = merperson });
        foreach (var monster in new[] { dragon, titan, demon, forgotten, elemental, generated, animal })
            monster.NotableKills.AddRange([
                new HfDied([], world) { Id = 2, HistoricalFigure = dwarf, Slayer = monster },
                new HfDied([], world) { Id = 3, HistoricalFigure = dwarf, Slayer = monster }
            ]);

        var cards = WorldRecordsCalculator.Calculate(world).Categories.Single(c => c.Id == "warfare").Cards;
        var entries = cards.Single(c => c.Id == "mundane_slayers").Entries;
        CollectionAssert.AreEqual(new[] { dwarf.Id, animalPerson.Id, antman.Id, merperson.Id }, entries.Select(e => e.Id).ToArray());
        Assert.IsTrue(entries.All(e => e.NumericValue == 1d));
        Assert.AreEqual(10, cards.Single(c => c.Id == "top_slayers").Entries.Count);
    }
}
