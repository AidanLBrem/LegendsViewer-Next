using LegendsViewer.Backend.Legends.Parser;
using LegendsViewer.Backend.Utilities;

namespace LegendsViewer.Backend.Legends.Various;

public class Skill
{
    private static readonly int[] PointCutoffs = { 29000, 26600, 24300, 22100, 20000, 18000, 16100, 14300, 12600, 11000, 9500, 8100,
                6800, 5600, 4500, 3500, 2600, 1800, 1100, 500, 1 };
    private static readonly string[] Titles = {
                "Legendary+5", "Legendary+4", "Legendary+3", "Legendary+2", "Legendary+1", "Legendary",
                "Grand Master", "High Master", "Master", "Great", "Accomplished", "Professional",
                "Expert", "Adept", "Talented", "Proficient", "Skilled", "Competent", "Adequate", "Novice", "Dabbling" };

    public string Name { get; set; } = "Unknown Skill";
    public int Points { get; set; }

    // The lowest displayed rank, Dabbling, is level zero.
    private int RankIndex => Array.FindIndex(PointCutoffs, cutoff => Points >= cutoff);
    internal int DisplayedLevel => RankIndex < 0 ? 0 : Titles.Length - 1 - RankIndex;
    public string Rank => RankIndex < 0 ? "Unknown" : Titles[RankIndex];

    public Skill(List<Property> properties)
    {
        foreach (Property property in properties)
        {
            switch (property.Name)
            {
                case "skill":
                    Name = Formatting.InitCaps(property.Value);
                    if (!SkillDictionary.IsKnownSkill(this))
                    {
                        property.Known = false;
                    }
                    break;
                case "total_ip":
                    Points = Convert.ToInt32(property.Value);
                    break;
            }
        }
    }

    public Skill(string skillName, int totalIp)
    {
        Name = Formatting.InitCaps(skillName);
        Points = totalIp;
    }
}