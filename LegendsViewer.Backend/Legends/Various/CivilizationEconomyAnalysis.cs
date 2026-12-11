using LegendsViewer.Backend.Legends.Enums;
using LegendsViewer.Backend.Legends.Events;
using LegendsViewer.Backend.Legends.WorldObjects;

namespace LegendsViewer.Backend.Legends.Various;

public sealed record CivilizationEconomySummary(int LivingFigures, int KnownAccounts, long? TotalWealth,
    double? WealthPerKnownFigure, int MoneyHistoryFigures, long TradeGains, long TradeLosses,
    long GamblingGains, long GamblingLosses, int FundingEvidenceFigures);

public static class CivilizationEconomyAnalysis
{
    public static void Apply(World world)
    {
        var entities = world.Entities.ToDictionary(e => e.Id);
        var figures = world.HistoricalFigures.ToDictionary(h => h.Id);
        foreach (var hf in world.HistoricalFigures)
        {
            hf.FundingEvidence.Clear();
            foreach (var e in hf.Events.OfType<HfsFormedIntrigueRelationship>().Distinct())
            {
                // Relationship events prove recruitment/offer context, never payment or amount.
                if (e.Action == IntrigueAction.InduceToEmbezzle || e.Action == IntrigueAction.BribeOfficial ||
                    e.Method == IntrigueMethod.Bribe || e.Method == IntrigueMethod.BlackmailOverEmbezzlement)
                {
                    if (e.TargetHf != hf && e.CorruptorHf != hf) continue;
                    var other = e.TargetHf == hf ? e.CorruptorHf : e.TargetHf;
                    hf.FundingEvidence.Add(new($"{e.Action} / {e.Method} ({(e.TargetHf == hf ? "target" : "initiator")})",
                        $"Year {e.Year} · {other?.Name ?? "unknown figure"} · {e.RelevantEntity?.Name ?? "organization unknown"}"));
                }
            }
        }
        foreach (var owner in world.HistoricalFigures.Where(h => h.IntriguePlots.Count > 0))
        {
            var actors = owner.IntrigueActors.ToLookup(a => a.LocalId);
            foreach (var plot in owner.IntriguePlots.Where(p => string.Equals(p.Type, "grow funding network", StringComparison.OrdinalIgnoreCase)))
            {
                owner.FundingEvidence.Add(new("Funding network owner", $"Plot #{plot.LocalId} · potential funding, amount unknown"));
                foreach (var participant in plot.PlotActors)
                    foreach (var actor in actors[participant.ActorId])
                    {
                        if (!figures.TryGetValue(actor.HfId, out var hf) || hf == owner) continue;
                        if (!(participant.PlotRole?.Contains("source of funds", StringComparison.OrdinalIgnoreCase) == true ||
                            actor.Role?.Contains("source of funds", StringComparison.OrdinalIgnoreCase) == true)) continue;
                        hf.FundingEvidence.Add(new("Funding network source", $"{owner.Name} · plot #{plot.LocalId} · {entities.GetValueOrDefault(actor.StrategyEnId)?.Name ?? entities.GetValueOrDefault(actor.EntityId)?.Name ?? "organization unknown"}"));
                    }
            }
        }
        var groups = world.HistoricalFigures.Where(h => h.IsAlive)
            .Select(h => (Figure: h, Civ: ResolveCivilization(h, entities)))
            .Where(x => x.Civ != null).ToLookup(x => x.Civ!.Id, x => x.Figure);
        foreach (var entity in world.Entities.Where(e => e.IsCiv))
            entity.CivilizationEconomy = Summarize(groups[entity.Id]);
    }

    public static Entity? ResolveCivilization(HistoricalFigure h, IReadOnlyDictionary<int, Entity> entities)
    {
        // An exported native affiliation, including explicit no-civ (-1), is authoritative.
        if (h.AccountCivilizationId is int id)
            return entities.GetValueOrDefault(id)?.CurrentCiv;
        // Old sidecars: only assign an unambiguous current membership; former memberships
        // and criminal/enemy links are not citizenship.
        var candidates = h.RelatedEntities.Where(l => l.Type is EntityLinkType.Member or EntityLinkType.Position)
            .Select(l => l.Entity?.CurrentCiv).OfType<Entity>().DistinctBy(e => e.Id).Take(2).ToArray();
        return candidates.Length == 1 ? candidates[0] : null;
    }

    public static CivilizationEconomySummary Summarize(IEnumerable<HistoricalFigure> figures)
    {
        var living = figures.Where(h => h.IsAlive).DistinctBy(h => h.Id).ToArray();
        var known = living.Where(h => h.AccountBalance.HasValue).ToArray();
        long? total = known.Length == 0 ? null : known.Sum(h => (long)h.AccountBalance!.Value);
        var history = living.Select(h => h.MoneyHistory).OfType<MoneyHistorySummary>().ToArray();
        return new(living.Length, known.Length, total, total.HasValue ? (double)total.Value / known.Length : null,
            history.Length, history.Sum(h => h.TradeGains), history.Sum(h => h.TradeLosses),
            history.Sum(h => h.GamblingGains), history.Sum(h => h.GamblingLosses),
            living.Count(h => h.FundingEvidence.Count > 0));
    }
}
