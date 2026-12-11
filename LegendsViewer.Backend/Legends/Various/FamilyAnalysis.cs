using LegendsViewer.Backend.Legends.Enums;
using LegendsViewer.Backend.Legends.Events;
using LegendsViewer.Backend.Legends.WorldObjects;

namespace LegendsViewer.Backend.Legends.Various;

public enum FamilyKind { Dynasty, Bloodline, Extended }
public enum FamilyInheritance { Patrilineal, Matrilineal, Bilateral }

public record FamilyMember(int Id, string Name, string[] Offices, bool Royal, bool CivLeader, int BirthYear, int DeathYear, int NotableKills, string Relationship = "Extended relative");
public record FamilySummary(int Id, string Name, int Size, int Monarchs, int Leaders, int Officeholders, int Living);
public record FamilyLink(int Source, int Target, bool IsMarriage);
public record HistoricalFamily(FamilySummary Summary, FamilyMember[] Members, FamilyLink[] Links);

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

    public static FamilyInheritance ResolveInheritance(FamilyKind kind, FamilyInheritance? inheritance = null) =>
        kind == FamilyKind.Extended ? FamilyInheritance.Bilateral :
        inheritance ?? (kind == FamilyKind.Dynasty ? FamilyInheritance.Patrilineal : FamilyInheritance.Bilateral);

    public static Dictionary<int, HistoricalFamily> Calculate(World world, FamilyKind kind = FamilyKind.Dynasty,
        FamilyInheritance? inheritance = null)
    {
        var mode = ResolveInheritance(kind, inheritance);
        var figures = world.HistoricalFigures.ToDictionary(h => h.Id);
        var children = new Dictionary<int, HashSet<int>>();
        var spouses = new Dictionary<int, HashSet<int>>();
        var hasParent = new HashSet<int>();
        var parentRoles = new Dictionary<(int Parent, int Child), int>();
        const int Father = 1, Mother = 2;
        void RecordParent(int parent, int child, int role)
        {
            var key = (parent, child);
            parentRoles[key] = parentRoles.GetValueOrDefault(key) | role;
        }
        var roots = figures.Keys.ToDictionary(id => id);
        int Root(int id)
        {
            while (roots[id] != id)
            {
                roots[id] = roots[roots[id]];
                id = roots[id];
            }
            return id;
        }
        static void Add(Dictionary<int, HashSet<int>> index, int from, int to)
        {
            if (!index.TryGetValue(from, out var targets)) index[from] = targets = [];
            targets.Add(to);
        }
        foreach (var (source, target, type) in RecordedLinks(world))
        {
            if (source == target || !figures.ContainsKey(source) || !figures.ContainsKey(target)) continue;
            switch (type)
            {
                case HistoricalFigureLinkType.Mother:
                    RecordParent(target, source, Mother);
                    break;
                case HistoricalFigureLinkType.Father:
                    RecordParent(target, source, Father);
                    break;
                case HistoricalFigureLinkType.Child:
                    RecordParent(source, target, 0);
                    break;
                case HistoricalFigureLinkType.Spouse:
                case HistoricalFigureLinkType.ExSpouse:
                case HistoricalFigureLinkType.FormerSpouse:
                case HistoricalFigureLinkType.DeceasedSpouse:
                    Add(spouses, source, target);
                    Add(spouses, target, source);
                    break;
                default:
                    continue;
            }
            if (kind == FamilyKind.Extended)
            {
                int a = Root(source), b = Root(target);
                roots[Math.Max(a, b)] = Math.Min(a, b);
            }
        }

        // A child's explicit father/mother link takes precedence over a generic
        // child link. If only the latter exists, use a known male/female caste;
        // unknown parent roles cannot establish a sex-specific descent edge.
        if (kind != FamilyKind.Extended)
            foreach (var (pair, recordedRole) in parentRoles)
            {
                int role = recordedRole;
                if (role == 0)
                {
                    var caste = figures[pair.Parent].Caste;
                    if (string.Equals(caste, "male", StringComparison.OrdinalIgnoreCase)) role = Father;
                    else if (string.Equals(caste, "female", StringComparison.OrdinalIgnoreCase)) role = Mother;
                }
                if (mode != FamilyInheritance.Bilateral &&
                    role != (mode == FamilyInheritance.Patrilineal ? Father : Mother)) continue;
                Add(children, pair.Parent, pair.Child);
                hasParent.Add(pair.Child);
            }

        var recordedChildren = parentRoles.Keys.ToLookup(pair => pair.Parent, pair => pair.Child);
        var assignments = world.Entities.SelectMany(entity => entity.EntityPositionAssignments
            .Where(a => a.HistoricalFigure != null && a.PositionId >= 0)
            .Select(a => (Figure: a.HistoricalFigure!.Id, Position: new HfPosition(entity, null, null, a.PositionId, ""))))
            .ToLookup(a => a.Figure, a => a.Position);
        var profiles = new Dictionary<int, FamilyMember>();
        FamilyMember Profile(int id)
        {
            if (!profiles.TryGetValue(id, out var member))
                profiles[id] = member = Member(figures[id], assignments[id]);
            return member;
        }
        var families = new Dictionary<int, HistoricalFamily>();
        void Store(int id, IEnumerable<FamilyMember> group, string? name = null)
        {
            var members = group.OrderByDescending(m => m.Royal).ThenByDescending(m => m.CivLeader)
                .ThenByDescending(m => m.Offices.Length).ThenBy(m => m.Id).ToArray();
            if (members.Length < 2) return;
            var summary = new FamilySummary(id, name ?? $"Family of {members[0].Name}", members.Length,
                members.Count(m => m.Royal), members.Count(m => m.CivLeader), members.Count(m => m.Offices.Length > 0),
                members.Count(m => m.DeathYear == -1));
            var ids = members.Select(m => m.Id).ToHashSet();
            var links = new List<FamilyLink>();
            foreach (var source in ids)
            {
                foreach (var child in recordedChildren[source])
                    if (ids.Contains(child)) links.Add(new(source, child, false));
                if (spouses.TryGetValue(source, out var partners))
                    foreach (var partner in partners)
                        if (source < partner && ids.Contains(partner)) links.Add(new(source, partner, true));
            }
            families.Add(id, new HistoricalFamily(summary, members, links.ToArray()));
        }
        if (kind == FamilyKind.Extended)
        {
            foreach (var group in figures.Keys.GroupBy(Root).Where(g => g.Count() > 1))
                Store(group.Key, group.Select(Profile));
            return families;
        }

        // Founders have descendants but no parent in the selected descent graph.
        // Children of either sex belong; only matching parental roles transmit membership.
        foreach (int founder in children.Keys.Where(id => !hasParent.Contains(id)).Order())
        {
            var blood = new HashSet<int> { founder };
            var pending = new Stack<int>();
            pending.Push(founder);
            while (pending.TryPop(out int current))
                if (children.TryGetValue(current, out var descendants))
                    foreach (int child in descendants)
                        if (blood.Add(child)) pending.Push(child);

            var marriedIn = new HashSet<int>();
            if (kind == FamilyKind.Dynasty)
                foreach (int relative in blood)
                    if (spouses.TryGetValue(relative, out var partners))
                        foreach (int partner in partners)
                            if (!blood.Contains(partner)) marriedIn.Add(partner);

            var members = blood.Select(id => Profile(id) with
                { Relationship = id == founder ? "Founder" : "Blood descendant" })
                .Concat(marriedIn.Select(id => Profile(id) with { Relationship = "Married in" }));
            Store(founder, members, $"{kind} of {Profile(founder).Name}");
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
            offices.Order(StringComparer.OrdinalIgnoreCase).ToArray(), royal, leader, hf.BirthYear, hf.DeathYear, hf.NotableKills.Count);
    }
}
