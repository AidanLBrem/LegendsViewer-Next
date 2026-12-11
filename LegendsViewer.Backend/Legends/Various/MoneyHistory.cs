using System.Text.Json;
using System.Text.Json.Serialization;
using LegendsViewer.Backend.Legends.WorldObjects;

namespace LegendsViewer.Backend.Legends.Various;

public sealed record MoneyEvent(
    [property: JsonPropertyName("event_id")] int? EventId,
    [property: JsonPropertyName("hf_id")] int? FigureId,
    [property: JsonPropertyName("year")] int? Year,
    [property: JsonPropertyName("kind")] string Kind,
    [property: JsonPropertyName("delta")] long? Delta,
    [property: JsonPropertyName("entity_id")] int? EntityId,
    [property: JsonPropertyName("source_site_id")] int? SourceSiteId,
    [property: JsonPropertyName("destination_site_id")] int? DestinationSiteId);

public sealed record MoneySource(string Kind, string Location, long Gains, long Losses, int Count);
public sealed record MoneyHistorySummary(long TradeGains, long TradeLosses, int TradeCount,
    long GamblingGains, long GamblingLosses, int GamblingCount, MoneySource[] Sources);
public sealed record FundingEvidence(string Kind, string Source);

public static class MoneyHistory
{
    public static MoneyEvent[]? Read(JsonElement root)
    {
        if (!root.TryGetProperty("money_events_available", out var available) || available.ValueKind != JsonValueKind.True)
            return null;
        if (!root.TryGetProperty("money_events", out var raw)) return [];
        var events = raw.Deserialize<MoneyEvent[]>() ?? throw new JsonException("Invalid money events.");
        var ids = new HashSet<int>();
        foreach (var e in events)
            if (e == null || e.EventId is not >= 0 || e.FigureId == null || e.Year == null ||
                e.Delta is null or < -4294967295L or > 4294967295L ||
                e.Kind is not ("trade" or "gambling") || !ids.Add(e.EventId.Value))
                throw new JsonException("Invalid or duplicate money event.");
        return events;
    }

    private static readonly MoneyHistorySummary Empty = new(0, 0, 0, 0, 0, 0, []);

    public static void Apply(MoneyEvent[]? events, IEnumerable<HistoricalFigure> figures,
        Func<int, string?>? siteName = null, Func<int, string?>? entityName = null)
    {
        if (events == null) return;
        var lookup = events.ToLookup(e => e.FigureId!.Value);
        foreach (var figure in figures)
        {
            var rows = lookup[figure.Id].ToArray();
            if (rows.Length == 0)
            {
                figure.MoneyHistory = Empty;
                continue;
            }
            var trade = rows.Where(e => e.Kind == "trade").ToArray();
            var gamble = rows.Where(e => e.Kind == "gambling").ToArray();
            static long Gains(IEnumerable<MoneyEvent> entries) => entries.Sum(e => Math.Max(0, e.Delta!.Value));
            static long Losses(IEnumerable<MoneyEvent> entries) => entries.Sum(e => Math.Max(0, -e.Delta!.Value));
            string Site(int? id) => id is >= 0 ? siteName?.Invoke(id.Value) ?? $"site #{id}" : "unknown site";
            string Entity(int id) => entityName?.Invoke(id) ?? $"entity #{id}";
            var sources = rows.GroupBy(e => (e.Kind, e.SourceSiteId, e.DestinationSiteId, e.EntityId))
                .Select(g => new MoneySource(g.Key.Kind,
                    Site(g.Key.SourceSiteId) + (g.Key.Kind == "trade" ? $" → {Site(g.Key.DestinationSiteId)}" : "") +
                    (g.Key.EntityId is >= 0 ? $" · {Entity(g.Key.EntityId.Value)}" : ""),
                    Gains(g), Losses(g), g.Count()))
                .OrderByDescending(g => g.Gains).ThenByDescending(g => g.Losses).ToArray();
            figure.MoneyHistory = new(Gains(trade), Losses(trade), trade.Length,
                Gains(gamble), Losses(gamble), gamble.Length, sources);
        }
    }
}
