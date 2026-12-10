using LegendsViewer.Backend.Legends.Interfaces;
using LegendsViewer.Backend.Legends.Parser;
using LegendsViewer.Backend.Utilities;

namespace LegendsViewer.Backend.Legends.Various;

public class CreatureInfo
{
    public static readonly CreatureInfo Unknown = new("UNKNOWN");
    public string Id { get; set; } = string.Empty;

    // Optional native adult caste rating; export only when all relevant castes agree.
    public int? NativeCombatRating { get; set; }
    public int? AdultBodySize { get; set; }
    public Dictionary<string, CreatureCasteStats> CasteStats { get; } = new(StringComparer.OrdinalIgnoreCase);
    public string? Description { get; set; }

    // Legends Plus exports flags even when it omits the creature's prose.
    // Keep only explicitly documented positive flags; absence is not evidence.
    private readonly HashSet<string> _recordedTraits = new(StringComparer.OrdinalIgnoreCase);
    private static readonly Dictionary<string, string> TraitLabels = new(StringComparer.OrdinalIgnoreCase)
    {
        ["has_any_large_predator"] = "Large predator",
        ["has_any_carnivore"] = "Carnivorous",
        ["has_any_can_swim"] = "Can swim",
        ["has_any_flier"] = "Can fly",
        ["has_any_fireimmune"] = "Fire immune",
        ["has_any_not_fireimmune"] = "Not fire immune",
        ["has_any_not_living"] = "Nonliving",
        ["has_any_has_blood"] = "Has blood",
        ["has_any_grasp"] = "Has grasping body parts",
        ["has_any_feature_beast"] = "Feature beast",
        ["has_any_titan"] = "Titan",
        ["has_any_megabeast"] = "Megabeast",
        ["has_any_demon"] = "Demon",
        ["has_any_real_world_extinct"] = "Extinct in the real world"
    };
    public string? RecordedTraitSummary
    {
        get
        {
            var traits = TraitLabels.Where(p => _recordedTraits.Contains(p.Key)).Select(p => p.Value).ToList();
            if (_recordedTraits.Contains("all_castes_alive")) traits.Add("All castes are living");
            if (_recordedTraits.Contains("biome_subterranean_chasm")) traits.Add("Subterranean chasm habitat");
            if (_recordedTraits.Contains("biome_subterranean_water")) traits.Add("Subterranean water habitat");
            return traits.Count == 0 ? null : string.Join(" · ", traits);
        }
    }
    public string? DescriptionForCaste(string caste) => CasteDescription(caste) ?? Description;

    public string? CasteDescription(string caste)
    {
        if (CasteStats.TryGetValue(caste ?? string.Empty, out var stats) && !string.IsNullOrWhiteSpace(stats.Description))
            return stats.Description;
        if (CasteStats.Count == 1 && (string.IsNullOrWhiteSpace(caste) || CasteStats.ContainsKey("DEFAULT")))
        {
            var description = CasteStats.Values.First().Description;
            if (!string.IsNullOrWhiteSpace(description)) return description;
        }
        return null;
    }

    public string RecordLabel(string caste, bool includeDescription = true)
    {
        var description = includeDescription ? DescriptionForCaste(caste) : null;
        var label = string.IsNullOrWhiteSpace(description) ? NameSingular : $"{NameSingular} — {description}";
        return string.IsNullOrWhiteSpace(caste) || string.Equals(caste, "default", StringComparison.OrdinalIgnoreCase)
            ? label : $"{label} · {caste}";
    }
    public int? KnownAdultSize => AdultBodySize ?? VanillaCombatSizes.Find(Id);
    public int? SizeForCaste(string caste) => CasteStats.TryGetValue(caste ?? string.Empty, out var stats) ? stats.AdultBodySize ?? KnownAdultSize : KnownAdultSize;
    public int? NativeForCaste(string caste) => CasteStats.TryGetValue(caste ?? string.Empty, out var stats) ? stats.NativeArmyStrength ?? NativeCombatRating : NativeCombatRating;
    public int? EstimatedCombatRating
    {
        get
        {
            int? size = KnownAdultSize;
            return size is > 0 ? Math.Max(1, size.Value / 50) : null;
        }
    }

    public string NameSingular { get; set; } = string.Empty;
    public string NamePlural { get; set; } = string.Empty;

    public CreatureInfo(List<Property> properties, IWorld world)
    {
        foreach (Property property in properties)
        {
            switch (property.Name)
            {
                case "creature_id": Id = string.Intern(property.Value); break;
                case "native_combat_rating":
                    NativeCombatRating = int.TryParse(property.Value, out int rating) && rating > 0 ? rating : null;
                    break;
                case "adult_body_size":
                    AdultBodySize = int.TryParse(property.Value, out int size) && size > 0 ? size : null;
                    break;
                case "description": Description = property.Value; break;
                case "name_singular": NameSingular = string.Intern(Formatting.FormatRace(property.Value)); break;
                case "name_plural": NamePlural = string.Intern(Formatting.FormatRace(property.Value)); break;
                // TODO read the other properties and use them
                default:
                    if (TraitLabels.ContainsKey(property.Name) ||
                        property.Name is "all_castes_alive" or "biome_subterranean_chasm" or "biome_subterranean_water")
                        _recordedTraits.Add(property.Name);
                    property.Known = true;
                    break;
            }
        }
    }

    public CreatureInfo(string identifier)
    {
        Id = identifier.ToLower();
        NameSingular = string.Intern(Formatting.FormatRace(identifier));
        NamePlural = string.Intern(Formatting.MakePopulationPlural(NameSingular));
    }

    public override string ToString()
    {
        return NameSingular ?? NamePlural ?? string.Empty;
    }
}


