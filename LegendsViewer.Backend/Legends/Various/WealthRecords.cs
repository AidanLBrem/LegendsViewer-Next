using LegendsViewer.Backend.Contracts;
using LegendsViewer.Backend.Extensions;
using LegendsViewer.Backend.Legends.Extensions;
using LegendsViewer.Backend.Legends.WorldObjects;

namespace LegendsViewer.Backend.Legends.Various;

public static class WealthRecords
{
    public static RecordCategoryDto Calculate(World world)
    {
        var people = Card("richest_people", "Richest Living Historical Figures", "Abstract personal account balance");
        foreach (var hf in world.HistoricalFigures.Where(h => h.IsAlive && h.AccountBalance is > 0)
                     .OrderByDescending(h => h.AccountBalance).ThenBy(h => h.Id).Take(10))
            people.Entries.Add(new RecordEntryDto
            {
                Rank = people.Entries.Count + 1, Id = hf.Id, Name = hf.Name, ObjectType = "hf",
                LinkHtml = hf.ToLink(), Race = hf.GetRaceString(), NumericValue = hf.AccountBalance!.Value,
                Value = $"{hf.AccountBalance.Value:N0}", DetailText = "Recorded abstract funds at export; excludes possessions."
            });

        var known = world.HistoricalFigures.Where(h => h.IsAlive && h.AccountBalance.HasValue)
            .ToDictionary(h => h.Id, h => (long)h.AccountBalance!.Value);
        var dynasties = Card("richest_dynasties", "Wealthiest Living Dynasties", "Sum of known living members' balances");
        var familyBalances = world.GetFamilies().Values.Select(f =>
        {
            var living = f.Members.Where(m => m.DeathYear == -1).Select(m => m.Id).Distinct().ToArray();
            var recorded = living.Where(known.ContainsKey).ToArray();
            return (Family: f, Living: living.Length, Known: recorded.Length, Balance: recorded.Sum(id => known[id]));
        });
        foreach (var f in familyBalances.Where(f => f.Known > 0 && f.Balance > 0)
                     .OrderByDescending(f => f.Balance).ThenBy(f => f.Family.Summary.Id).Take(10))
            dynasties.Entries.Add(new RecordEntryDto
            {
                Rank = dynasties.Entries.Count + 1, Id = f.Family.Summary.Id, Name = f.Family.Summary.Name,
                ObjectType = "families", NumericValue = f.Balance, Value = $"{f.Balance:N0}",
                Subtitle = $"{f.Known:N0} of {f.Living:N0} living members with recorded balances",
                DetailText = "Patrilineal dynasty; sum of known signed balances, not total family net worth."
            });

        return new RecordCategoryDto
        {
            Id = "wealth", Title = "Wealth & Accounts", Icon = "mdi-cash-multiple",
            Cards = [people, dynasties,
                EntityCard(world.Entities.Where(e => e.IsCiv), "civilization_accounts", "Civilization Accounts (Experimental)"),
                EntityCard(world.Entities.Where(e => !e.IsCiv), "organization_accounts", "Other Entity Accounts (Experimental)")]
        };
    }

    private static RecordCardDto Card(string id, string title, string metric) =>
        new() { Id = id, Title = title, MetricName = metric, Icon = "mdi-cash-multiple" };

    private static RecordCardDto EntityCard(IEnumerable<Entity> entities, string id, string title)
    {
        var card = Card(id, title, "Raw account balance (worldgen-only/unsaved)");
        foreach (var e in entities.Where(e => e.AccountBalance is > 0)
                     .OrderByDescending(e => e.AccountBalance).ThenBy(e => e.Id).Take(10))
            card.Entries.Add(new RecordEntryDto
            {
                Rank = card.Entries.Count + 1, Id = e.Id, Name = e.Name, ObjectType = "entity",
                LinkHtml = e.ToLink(), NumericValue = e.AccountBalance!.Value, Value = $"{e.AccountBalance.Value:N0}",
                DetailText = "Native world-generation account; persistence is unverified and this is not total wealth."
            });
        return card;
    }
}
