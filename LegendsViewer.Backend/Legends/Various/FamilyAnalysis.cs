using LegendsViewer.Backend.Legends.Enums;
using LegendsViewer.Backend.Legends.Events;
using LegendsViewer.Backend.Legends.WorldObjects;

namespace LegendsViewer.Backend.Legends.Various;

public record FamilyMember(int Id, string Name, string[] Offices, bool Royal, bool CivLeader);
public record FamilySummary(int Id, string Name, int Size, int Monarchs, int Leaders, int Officeholders);
public record HistoricalFamily(FamilySummary Summary, FamilyMember[] Members);

public static class FamilyAnalysis
{
    internal static IEnumerable<(int Source, int Target, HistoricalFigureLinkType Type)> RecordedLinks(World world)
    {
        foreach (var hf in world.HistoricalFigures)
            foreach (var link in hf.RelatedHistoricalFigures)
                if (link.HistoricalFigure != null)
                    yield return (hf.Id, link.HistoricalFigure.Id, link.Type);

        foreach (var ev in world.Events)
        {
            if (ev is AddHfhfLink added && added.HistoricalFigure != null && added.HistoricalFigureTarget != null)
                yield return (added.HistoricalFigure.Id, added.HistoricalFigureTarget.Id, added.LinkType);
            else if (ev is RemoveHfHfLink removed && removed.HistoricalFigure != null && removed.HistoricalFigureTarget != null)
                yield return (removed.HistoricalFigure.Id, removed.HistoricalFigureTarget.Id, removed.LinkType);
        }
    }

    public static Dictionary<int, HistoricalFamily> Calculate(World world)
    {
        var roots = world.HistoricalFigures.ToDictionary(h => h.Id, h => h.Id);
        int Root(int id)
        {
            while (roots[id] != id)
            {
                roots[id] = roots[roots[id]];
                id = roots[id];
            }
            return id;
        }

        foreach (var (source, target, type) in RecordedLinks(world))
        {
            if (type is not (HistoricalFigureLinkType.Mother or HistoricalFigureLinkType.Father or
                HistoricalFigureLinkType.Child or HistoricalFigureLinkType.Spouse or HistoricalFigureLinkType.ExSpouse
                or HistoricalFigureLinkType.FormerSpouse or HistoricalFigureLinkType.DeceasedSpouse)) continue;
            if (!roots.ContainsKey(source) || !roots.ContainsKey(target)) continue;
            int a = Root(source), b = Root(target);
            roots[Math.Max(a, b)] = Math.Min(a, b);
        }

        var assignments = world.Entities.SelectMany(entity => entity.EntityPositionAssignments
            .Where(a => a.HistoricalFigure != null && a.PositionId >= 0)
            .Select(a => (Figure: a.HistoricalFigure!.Id, Position: new HfPosition(entity, null, null, a.PositionId, ""))))
            .ToLookup(a => a.Figure, a => a.Position);
        var families = new Dictionary<int, HistoricalFamily>();
        foreach (var group in world.HistoricalFigures.GroupBy(h => Root(h.Id)).Where(g => g.Count() > 1))
        {
            var members = group.Select(h => Member(h, assignments[h.Id])).OrderByDescending(m => m.Royal).ThenByDescending(m => m.CivLeader)
                .ThenByDescending(m => m.Offices.Length).ThenBy(m => m.Id).ToArray();
            var summary = new FamilySummary(group.Key, $"Family of {members[0].Name}", members.Length,
                members.Count(m => m.Royal), members.Count(m => m.CivLeader), members.Count(m => m.Offices.Length > 0));
            families.Add(group.Key, new HistoricalFamily(summary, members));
        }
        return families;
    }

    private static readonly HashSet<string> RoyalTitles = new(StringComparer.OrdinalIgnoreCase)
        { "monarch", "king", "queen", "emperor", "empress", "high king", "high queen" };

    private static FamilyMember Member(HistoricalFigure hf, IEnumerable<HfPosition> assignments)
    {
        bool royal = false, leader = hf.IsMainCivLeader;
        var offices = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        // Base legends files can identify a position holder without exporting the office title.
        var linkedPositions = hf.RelatedEntities.Where(l => l.PositionId >= 0 ||
                l.Type is EntityLinkType.Position or EntityLinkType.FormerPosition)
            .Select(l => new HfPosition(l.Entity, l.StartYear, l.EndYear,
                l.Entity?.EntityPositionAssignments.Find(a => a.Id == l.PositionId)?.PositionId ?? -1, ""));
        foreach (var position in (hf.Positions ?? []).Concat(assignments).Concat(linkedPositions))
        {
            var definition = position.PositionId < 0 ? null : position.Entity?.EntityPositions.Find(p => p.Id == position.PositionId);
            string title = definition?.GetTitleByCaste(hf.Caste) ?? position.Title;
            royal |= RoyalTitles.Contains(title) || RoyalTitles.Contains(position.Title) ||
                RoyalTitles.Contains(definition?.Name ?? "");
            leader |= position.PositionId == 0 && position.Entity?.IsCiv == true;
            if (string.IsNullOrWhiteSpace(title)) title = "Unnamed office";
            offices.Add(position.Entity == null ? title : $"{title} of {position.Entity.Name}");
        }
        return new(hf.Id, string.IsNullOrWhiteSpace(hf.Name) ? $"Figure #{hf.Id}" : hf.Name,
            offices.Order(StringComparer.OrdinalIgnoreCase).ToArray(), royal, leader);
    }
}
