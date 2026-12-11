using LegendsViewer.Backend.Legends.Various;
using LegendsViewer.Backend.Legends.WorldObjects;

namespace LegendsViewer.Backend.Tests.Legends;

[TestClass]
public class HistoricalEquipmentTests
{
    [TestMethod]
    public void GenericQualityAndTrainingUseRecordedMaterial()
    {
        var figure = new HistoricalFigure { Id = 1, Skills = [new("AXE", 20000), new("DODGING", 20000)] };
        figure.EquipmentProfile = new(1, 0, false, true, false, 30, 5, 0, -1, -1);
        Assert.AreEqual(480d, IndividualCombatStrength.ExportEstimate(120, figure));
        figure.EquipmentProfile = figure.EquipmentProfile with { ProfessionId = 103 };
        Assert.AreEqual(48d, IndividualCombatStrength.ExportEstimate(120, figure));
        figure.EquipmentProfile = null;
        Assert.AreEqual(260d, IndividualCombatStrength.ExportEstimate(120, figure));
    }

    [TestMethod]
    public void SpecificEquipmentSelectsBestWeaponAndAddsShieldAndArmor()
    {
        var categories = new[] { "AXE", "SWORD", "DAGGER", "MACE", "HAMMER", "SPEAR", "CROSSBOW", "PIKE", "WHIP", "BOW", "BLOWGUN", "SHIELD", "ARMOR" };
        var slots = categories.Select(c => new HistoricalEquipmentSlot(c, c switch
        {
            "AXE" => 40, "SWORD" => 60, "SHIELD" => 20, "ARMOR" => 30, _ => 0
        }, -1)).ToArray();
        var figure = new HistoricalFigure { Id = 1, Skills = [new("AXE", 20000), new("SHIELD", 20000)] };
        figure.EquipmentProfile = new(1, 0, true, false, false, 999, 5, 0, -1, -1, slots);
        Assert.AreEqual(270d, IndividualCombatStrength.ExportEstimate(120, figure));
    }

    [TestMethod]
    public void OptionalSidecarMatchesOnlyFigureIds()
    {
        var a = new HistoricalFigure { Id = 1 };
        var b = new HistoricalFigure { Id = 2 };
        Assert.AreEqual(0, HistoricalEquipmentImport.Apply("{}", [a, b]));
        Assert.AreEqual(1, HistoricalEquipmentImport.Apply("""
            {"equipment_profiles":[{"hf_id":2,"material_bonus":30}]}
            """, [a, b]));
        Assert.IsNull(a.EquipmentProfile);
        Assert.AreEqual(30, b.EquipmentProfile!.MaterialBonus);
    }
}
