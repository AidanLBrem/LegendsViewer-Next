using System.Text;
using LegendsViewer.Backend.Legends.Various;
using LegendsViewer.Backend.Legends.Interfaces;
using LegendsViewer.Backend.Legends.Enums;
using LegendsViewer.Backend.Legends.Extensions;
using LegendsViewer.Backend.Legends.Parser;
using LegendsViewer.Backend.Legends.WorldObjects;

namespace LegendsViewer.Backend.Legends.Events;

public class TacticalSituation : WorldEvent
{
    public HistoricalFigure? AttackerTactician { get; set; }
    public HistoricalFigure? DefenderTactician { get; set; }
    public int? AttackerTacticsRoll { get; set; }
    public int? DefenderTacticsRoll { get; set; }
    public TacticalSituationType Situation { get; set; }
    public Site? Site { get; set; }
    public int StructureId { get; set; }
    public Structure? Structure { get; set; }
    public WorldRegion? Region { get; set; }
    public UndergroundRegion? UndergroundRegion { get; set; }

    public TacticalSituation(List<Property> properties, IWorld world)
        : base(properties, world)
    {
        foreach (Property property in properties)
        {
            switch (property.Name)
            {
                case "a_tactician_hfid": AttackerTactician = world.GetHistoricalFigure(Convert.ToInt32(property.Value)); break;
                case "d_tactician_hfid": DefenderTactician = world.GetHistoricalFigure(Convert.ToInt32(property.Value)); break;
                case "a_tactics_roll": AttackerTacticsRoll = Convert.ToInt32(property.Value); break;
                case "d_tactics_roll": DefenderTacticsRoll = Convert.ToInt32(property.Value); break;
                case "situation":
                    switch (property.Value)
                    {
                        case "neither favored":
                            Situation = TacticalSituationType.NeitherFavored;
                            break;
                        case "a slightly favored":
                            Situation = TacticalSituationType.AttackersSlightlyFavored;
                            break;
                        case "d slightly favored":
                            Situation = TacticalSituationType.DefendersSlightlyFavored;
                            break;
                        case "a strongly favored":
                            Situation = TacticalSituationType.AttackersStronglyFavored;
                            break;
                        case "d strongly favored":
                            Situation = TacticalSituationType.DefendersStronglyFavored;
                            break;
                        default:
                            property.Known = false;
                            break;
                    }
                    break;
                case "site_id": Site = world.GetSite(Convert.ToInt32(property.Value)); break;
                case "structure_id": StructureId = Convert.ToInt32(property.Value); break;
                case "subregion_id": Region = world.GetRegion(Convert.ToInt32(property.Value)); break;
                case "feature_layer_id": UndergroundRegion = world.GetUndergroundRegion(Convert.ToInt32(property.Value)); break;
                case "start":
                    // TODO last checked in version 0.44.10
                    property.Known = true;
                    break;
            }
        }
        if (Site != null)
        {
            Structure = Site.Structures.Find(structure => structure.LocalId == StructureId);
        }
        AttackerTactician.AddEvent(this);
        DefenderTactician.AddEvent(this);
        Site.AddEvent(this);
        Structure.AddEvent(this);
        Region.AddEvent(this);
        UndergroundRegion.AddEvent(this);
    }

    private void AppendCommandTraining(StringBuilder text, string side, HistoricalFigure? tactician)
    {
        if (tactician == null) return;
        var skills = tactician.Skills
            .Where(s => s.Name is "Military Tactics" or "Leadership" or "Organization")
            .GroupBy(s => s.Name)
            .Select(g => g.Max(s => s.Points))
            .Where(points => points > 0).ToList();
        if (skills.Count == 0) return;

        decimal? fraction = IndividualCombatStrength.SupportsEstimate(tactician)
            ? IndividualCombatStrength.HistoricalSkillFraction(tactician, Year, World?.CurrentYear) : null;
        long bonus = skills.Sum(points => (long)(points * (fraction ?? 1) / 50));
        string timing = fraction.HasValue ? "estimated at battle" : "at export";
        text.Append($" {side} command training {timing} adds {bonus:N0} to the upper bound of each of the two tactical rolls.");
    }

    internal string DescribeContest(bool link, DwarfObject? pov)
    {
        string Side(HistoricalFigure? figure, string side, int? roll)
        {
            string name = figure?.ToLink(link, pov, this) ?? $"the {side} commander";
            if (figure != null) name += $" ({side})";
            return roll.HasValue ? $"{name} [{roll}]" : name;
        }

        string attacker = Side(AttackerTactician, "attacking", AttackerTacticsRoll);
        string defender = Side(DefenderTactician, "defending", DefenderTacticsRoll);
        if (!AttackerTacticsRoll.HasValue || !DefenderTacticsRoll.HasValue)
            return $"{attacker} faced {defender}";
        if (AttackerTacticsRoll == DefenderTacticsRoll)
            return $"{attacker} and {defender} tied on tactics";
        return AttackerTacticsRoll > DefenderTacticsRoll
            ? $"{attacker} outmaneuvered {defender}"
            : $"{defender} outmaneuvered {attacker}";
    }

    internal string PositionalOutcome => Situation switch
    {
        TacticalSituationType.NeitherFavored => "Neither side had a positional advantage",
        TacticalSituationType.AttackersSlightlyFavored => "Slight positional advantage for the attackers",
        TacticalSituationType.DefendersSlightlyFavored => "Slight positional advantage for the defenders",
        TacticalSituationType.AttackersStronglyFavored => "Strong positional advantage for the attackers",
        TacticalSituationType.DefendersStronglyFavored => "Strong positional advantage for the defenders",
        _ => ""
    };

    public override string Print(bool link = true, DwarfObject? pov = null)
    {
        var sb = new StringBuilder(GetYearTime());
        sb.Append(DescribeContest(link, pov));
        if (PositionalOutcome.Length > 0)
            sb.Append(". ").Append(PositionalOutcome);
        if (Site != null)
        {
            sb.Append(" in ");
            sb.Append(Site.ToLink(link, pov, this));
        }
        sb.Append(PrintParentCollection(link, pov));
        sb.Append(".");
        AppendCommandTraining(sb, "Attacker", AttackerTactician);
        AppendCommandTraining(sb, "Defender", DefenderTactician);
        return sb.ToString();
    }
}

