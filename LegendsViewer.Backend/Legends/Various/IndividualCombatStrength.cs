using LegendsViewer.Backend.Legends.WorldObjects;

namespace LegendsViewer.Backend.Legends.Various;

/// <summary>
/// Export-based estimate, not the complete native historical-figure rating.
/// See docs/individual-combat-strength.md for verified arithmetic and assumptions.
/// </summary>
public static class IndividualCombatStrength
{
    private static readonly HashSet<string> MaterialSkills = new(StringComparer.OrdinalIgnoreCase)
    {
        "AXE", "SWORD", "DAGGER", "MACE", "HAMMER", "SPEAR", "CROSSBOW",
        "SHIELD", "ARMOR", "PIKE", "WHIP", "BOW", "BLOWGUN"
    };
    private static readonly HashSet<string> DefensiveSkills = new(StringComparer.OrdinalIgnoreCase)
    {
        "DISCIPLINE", "SITUATIONAL_AWARENESS", "WRESTLING", "BITE", "GRASP_STRIKE",
        "STANCE_STRIKE", "DODGING"
    };

    public const int AssumedMaterialBonus = 10;
    public record SkillPoints(long Material, long Defensive, long Melee = 0, long Tactics = 0)
    {
        public long Total => Material + Defensive;
        public long Experience => Total + Melee + Tactics;
    }

    public static SkillPoints Points(IEnumerable<Skill> skills)
    {
        long material = 0, defensive = 0, melee = 0, tactics = 0;
        // Export normally has one entry per token. Avoid inflating duplicate imports.
        foreach (var skill in skills.GroupBy(s => s.Name.Replace(' ', '_'), StringComparer.OrdinalIgnoreCase))
        {
            int points = Math.Max(0, skill.Max(s => s.Points));
            if (MaterialSkills.Contains(skill.Key)) material += points;
            if (DefensiveSkills.Contains(skill.Key)) defensive += points;
            if (skill.Key.Equals("MELEE_COMBAT", StringComparison.OrdinalIgnoreCase)) melee += points;
            if (skill.Key.Equals("MILITARY_TACTICS", StringComparison.OrdinalIgnoreCase)) tactics += points;
        }
        return new(material, defensive, melee, tactics);
    }

    public static bool SupportsEstimate(HistoricalFigure figure) =>
        !figure.Animated && !figure.Zombie && !figure.Skeleton && figure.UndeadTypes.Count == 0 &&
        string.IsNullOrEmpty(figure.AnimatedType) && figure.CreatureTypes.Count == 0 &&
        string.IsNullOrEmpty(figure.PreviousRace);

    // Native positive-IP arithmetic: min(80, 40 + trunc(IP / 500)).
    public static long SkillFactor(long points) => 40 + Math.Min(40, Math.Max(0, points) / 500);

    public static double Estimate(double casteRating, IEnumerable<Skill> skills)
    {
        return Estimate(casteRating, Points(skills));
    }

    // Reconstruct accumulated IP before applying the native factor and cap.
    // Maturity ages are conservative model defaults, not exported caste data.
    public static bool IsCombatSkill(string name)
    {
        string token = name.Replace(' ', '_');
        return MaterialSkills.Contains(token) || DefensiveSkills.Contains(token) ||
            token.Equals("MELEE_COMBAT", StringComparison.OrdinalIgnoreCase) ||
            token.Equals("RANGED_COMBAT", StringComparison.OrdinalIgnoreCase) ||
            token.Equals("THROW", StringComparison.OrdinalIgnoreCase) ||
            token.Equals("MISC_WEAPON", StringComparison.OrdinalIgnoreCase) ||
            token.Equals("MILITARY_TACTICS", StringComparison.OrdinalIgnoreCase);
    }

    public static decimal? HistoricalSkillFraction(HistoricalFigure figure, int battleYear, int? worldYear)
    {
        int? maturity = figure.Race?.Id.ToUpperInvariant() switch
        {
            "DWARF" => 12, "HUMAN" => 12, "ELF" => 12, "GOBLIN" => 12, "KOBOLD" => 12,
            _ => null
        };
        int? end = figure.DeathYear >= 0 ? figure.DeathYear : worldYear;
        if (!maturity.HasValue || figure.BirthYear < 0 || battleYear < 0 || !end.HasValue || battleYear > end.Value)
            return null;
        long adult = (long)figure.BirthYear + maturity.Value;
        if (end.Value <= adult || battleYear <= adult) return 0;
        return (decimal)(battleYear - adult) / (end.Value - adult);
    }

    public static SkillPoints HistoricalPoints(HistoricalFigure figure, int battleYear, int? worldYear)
    {
        decimal fraction = HistoricalSkillFraction(figure, battleYear, worldYear) ?? 0;
        var points = Points(figure.Skills);
        return new((long)(points.Material * fraction), (long)(points.Defensive * fraction));
    }

    // Export-time estimate: recorded material data instead of the assumed 10-point proxy.
    // Rebuild IP from exported skills: native cache fields can be stale or -1.
    // Do not use this method for past battles, whose equipment is not recorded.
    public static double ExportEstimate(double casteRating, HistoricalFigure figure)
    {
        var p = figure.EquipmentProfile;
        var points = Points(figure.Skills);
        if (p == null || (!p.SpecificItems && p.MaterialBonus < 0))
            return Estimate(casteRating, points);
        long equipment;
        if (p.SpecificItems)
        {
            if (p.Slots == null || p.Slots.Length != 13) return Estimate(casteRating, points);
            var ip = figure.Skills.GroupBy(s => s.Name.Replace(' ', '_'), StringComparer.OrdinalIgnoreCase)
                .ToDictionary(g => g.Key, g => (long)Math.Max(0, g.Max(s => s.Points)), StringComparer.OrdinalIgnoreCase);
            long Contribution(HistoricalEquipmentSlot slot) =>
                Math.Max(0L, slot.MaterialStrength) * SkillFactor(ip.GetValueOrDefault(slot.Category)) / 40;
            equipment = p.Slots.Where(s => s.Category is not ("SHIELD" or "ARMOR"))
                .Select(Contribution).DefaultIfEmpty(0).Max()
                + p.Slots.Where(s => s.Category is "SHIELD" or "ARMOR").Sum(Contribution);
        }
        else
        {
            long material = p.MaterialBonus;
            if (p.UseAverageQuality && p.AverageQuality > 0)
            {
                material = Math.Max(10, material);
                if (p.AverageQuality <= 5) material = material * (5 + p.AverageQuality) / 5;
            }
            equipment = material * SkillFactor(points.Material) / 40;
        }
        double rating = Math.Floor((casteRating + equipment) * SkillFactor(points.Defensive) / 40);
        return p.ProfessionId switch { 103 => Math.Floor(rating / 10), 104 => Math.Floor(rating / 100), _ => rating };
    }

    public static double Estimate(double casteRating, SkillPoints points)
    {
        // Only add the training increment over assumed untrained equipment.
        // Equipment itself is absent from exports; the 10-point proxy is a model choice.
        long trainingBonus = AssumedMaterialBonus * SkillFactor(points.Material) / 40 - AssumedMaterialBonus;
        return Math.Floor((casteRating + trainingBonus) * SkillFactor(points.Defensive) / 40);
    }
}
