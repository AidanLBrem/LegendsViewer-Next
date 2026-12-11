using System.Text.Json;
using System.Text.Json.Serialization;
using LegendsViewer.Backend.Legends.WorldObjects;

namespace LegendsViewer.Backend.Legends.Various;

public sealed record HistoricalEquipmentSlot(
    [property: JsonPropertyName("category")] string Category,
    [property: JsonPropertyName("material_strength")] int MaterialStrength,
    [property: JsonPropertyName("cached_skill_ip")] int CachedSkillIp);

public sealed record HistoricalEquipmentProfile(
    [property: JsonPropertyName("hf_id")] int FigureId,
    [property: JsonPropertyName("profession_id")] int ProfessionId,
    [property: JsonPropertyName("specific_items")] bool SpecificItems,
    [property: JsonPropertyName("use_average_equipment_quality")] bool UseAverageQuality,
    [property: JsonPropertyName("use_mythical_substances")] bool UseMythicalSubstances,
    [property: JsonPropertyName("material_bonus")] int MaterialBonus,
    [property: JsonPropertyName("average_quality")] int AverageQuality,
    [property: JsonPropertyName("equip_add")] int EquipAdd,
    [property: JsonPropertyName("cached_material_ip")] int CachedMaterialIp,
    [property: JsonPropertyName("cached_defensive_ip")] int CachedDefensiveIp,
    [property: JsonPropertyName("slots")] HistoricalEquipmentSlot[]? Slots = null);

public static class HistoricalEquipmentImport
{
    private static readonly HashSet<string> Categories = new(StringComparer.Ordinal)
    {
        "AXE", "SWORD", "DAGGER", "MACE", "HAMMER", "SPEAR", "CROSSBOW",
        "PIKE", "WHIP", "BOW", "BLOWGUN", "SHIELD", "ARMOR"
    };

    public static int Apply(string json, IEnumerable<HistoricalFigure> figures)
    {
        using var doc = JsonDocument.Parse(json);
        if (!doc.RootElement.TryGetProperty("equipment_profiles", out var raw)) return 0;
        var profiles = raw.Deserialize<HistoricalEquipmentProfile[]>()
            ?? throw new JsonException("Invalid equipment profiles.");
        var byId = new Dictionary<int, HistoricalEquipmentProfile>();
        foreach (var p in profiles)
        {
            if (p == null || p.FigureId < 0 || !byId.TryAdd(p.FigureId, p))
                throw new JsonException("Invalid or duplicate equipment profile figure ID.");
            if (p.SpecificItems && (p.Slots == null || p.Slots.Length != Categories.Count ||
                p.Slots.Any(s => s == null || s.Category == null || !Categories.Contains(s.Category)) ||
                p.Slots.Select(s => s.Category).Distinct(StringComparer.Ordinal).Count() != Categories.Count))
                throw new JsonException("Invalid specific equipment categories.");
        }
        int count = 0;
        foreach (var figure in figures)
            if (byId.TryGetValue(figure.Id, out var profile))
            {
                figure.EquipmentProfile = profile;
                count++;
            }
        return count;
    }
}
