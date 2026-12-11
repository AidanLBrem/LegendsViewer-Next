using System.Text.Json;
using LegendsViewer.Backend.Contracts;
using LegendsViewer.Backend.Extensions;
using LegendsViewer.Backend.Legends.Extensions;

namespace LegendsViewer.Backend.Legends.Various;

// The backfill marker is evidence of applied writes, not an inferred wealth delta.
// Older markers have aggregate statistics only; live journals retain at most 100 estates.
public sealed class InheritanceRecords
{
    public required int Version { get; init; }
    public BackfillState? Backfill { get; init; }
    public LiveState? Live { get; init; }

    public sealed class BackfillState
    {
        public required int Version { get; init; }
        public required int Year { get; init; }
        public required BackfillStats Stats { get; init; }
        public List<AccountChange>? AccountChanges { get; init; }
    }

    public sealed class BackfillStats
    {
        public required long PositiveEstates { get; init; }
        public required long Transfers { get; init; }
        public required long GrossHops { get; init; }
        public required long FinalLiving { get; init; }
        public required long DeadDecrease { get; init; }
        public required long DeadIncrease { get; init; }
        public required long Changes { get; init; }
        public required long LivingRecipients { get; init; }
        public required long InferredSpouses { get; init; }
    }

    public sealed class AccountChange
    {
        public required int Id { get; init; }
        public required int Before { get; init; }
        public required int After { get; init; }
        public required bool Living { get; init; }
        public long Delta => (long)After - Before;
    }

    public sealed class LiveState
    {
        public required int Version { get; init; }
        public required string Mode { get; init; }
        public required bool Enabled { get; init; }
        public required int StartYear { get; init; }
        public required long Estates { get; init; }
        public required long Distributed { get; init; }
        public required long Retained { get; init; }
        public List<Estate>? Recent { get; init; }
    }

    public sealed class Estate
    {
        public required int HfId { get; init; }
        public required int DeathYear { get; init; }
        public required int DeathSeconds { get; init; }
        public required long EstateAmount { get; init; }
        public required long Distributed { get; init; }
        public required long Retained { get; init; }
        public List<Recipient>? Recipients { get; init; }
    }

    public sealed class Recipient
    {
        public required int HfId { get; init; }
        public required long Amount { get; init; }
    }

    private static readonly JsonSerializerOptions Options = new() { PropertyNamingPolicy = JsonNamingPolicy.SnakeCaseLower };

    public static InheritanceRecords? Read(string json)
    {
        using var doc = JsonDocument.Parse(json);
        if (!doc.RootElement.TryGetProperty("inheritance", out var element)) return null;
        var state = element.Deserialize<InheritanceRecords>(Options);
        if (state == null || state.Version != 1) throw new JsonException("Unsupported inheritance export.");
        if (state.Backfill is { } backfill)
        {
            var s = backfill.Stats;
            if (backfill.Version != 1 || s == null || s.PositiveEstates < 0 || s.Transfers < 0 ||
                s.GrossHops < 0 || s.FinalLiving < 0 || s.DeadDecrease < 0 || s.DeadIncrease < 0 ||
                s.Changes < 0 || s.LivingRecipients < 0 || s.InferredSpouses < 0 ||
                s.DeadDecrease - s.DeadIncrease != s.FinalLiving || s.FinalLiving > s.GrossHops ||
                s.LivingRecipients > s.Changes)
                throw new JsonException("Invalid historical inheritance totals.");
            if (backfill.AccountChanges is { } changes &&
                (changes.Count > s.Changes || changes.Count > 200 ||
                 changes.Any(c => c == null || c.Id < 0 || c.Delta == 0 || (c.Living && c.Delta < 0)) ||
                 changes.Select(c => c.Id).Distinct().Count() != changes.Count))
                throw new JsonException("Invalid historical account change sample.");
        }
        if (state.Live is { } live)
        {
            if (live.Version != 1 || live.Mode is not ("apply" or "audit") || live.Estates < 0 ||
                live.Distributed < 0 || live.Retained < 0)
                throw new JsonException("Invalid live inheritance state.");
            if (live.Recent is { } recent && (recent.Count > 100 || recent.Count > live.Estates ||
                recent.Any(e => e == null || e.HfId < 0 || e.EstateAmount <= 0 || e.Distributed < 0 ||
                    e.Retained < 0 || e.EstateAmount - e.Distributed != e.Retained ||
                    (e.Recipients ?? []).Any(r => r == null || r.HfId < 0 || r.Amount <= 0) ||
                    (e.Recipients ?? []).Sum(r => (decimal)r.Amount) != e.Distributed)))
                throw new JsonException("Invalid recent inheritance journal.");
        }
        return state;
    }

    public static RecordCategoryDto Calculate(World world)
    {
        var state = world.Inheritance;
        var backfill = Card("inheritance_backfill", "Historical Backfill");
        var live = Card("inheritance_live", "Ongoing Inheritance");
        var category = new RecordCategoryDto
        {
            Id = "inheritance", Title = "Inheritance", Icon = "mdi-family-tree", Cards = [backfill, live]
        };

        if (state == null)
        {
            Add(backfill, "Backfill status", "Not exported", "Update and rerun the DFHack creature statistics exporter; no inference from balances.");
            Add(live, "Live status", "Not exported");
            return category;
        }
        if (state.Backfill is { } historical)
        {
            var s = historical.Stats;
            Add(backfill, "Backfill status", s.Transfers > 0 ? "Applied" : "Applied — no transfers", $"Applied in year {historical.Year}.");
            Add(backfill, "Net funds reaching living figures", s.FinalLiving);
            Add(backfill, "Living recipients", s.LivingRecipients);
            Add(backfill, "Positive estates considered", s.PositiveEstates);
            Add(backfill, "Transfer hops", s.Transfers);
            Add(backfill, "Gross funds moved across generations", s.GrossHops, "May count the same funds at multiple deaths.");
            Add(backfill, "Net decreases among deceased accounts", s.DeadDecrease);
            Add(backfill, "Net increases among deceased accounts", s.DeadIncrease);
            Add(backfill, "Changed accounts", s.Changes);
            Add(backfill, "Inferred spouse candidates", s.InferredSpouses);
            Add(backfill, "Conservation check", "Passed", "Net deceased decreases minus increases equals net living receipts.");
            if (historical.AccountChanges is not { } changes)
                Add(backfill, "Individual account changes", "Not recorded", "Older backfill markers preserve totals only; do not rerun backfill.");
            else
            {
                Add(backfill, "Individual account changes", $"{changes.Count:N0} of {s.Changes:N0}", "Up to 100 largest gains and 100 largest decreases at backfill time.");
                var gains = Card("inheritance_gains", "Largest Backfill Account Gains", "net gain at backfill time");
                var losses = Card("inheritance_losses", "Largest Backfill Account Decreases", "net decrease at backfill time");
                foreach (var change in changes.OrderByDescending(c => Math.Abs(c.Delta)).ThenBy(c => c.Id))
                {
                    var card = change.Delta > 0 ? gains : losses;
                    var entry = Figure(world, card, change.Id, Math.Abs(change.Delta));
                    entry.Subtitle = change.Living ? "Living at backfill" : "Deceased at backfill";
                    entry.DetailText = $"{change.Before:N0} → {change.After:N0}; net {change.Delta:+#,0;-#,0;0}";
                }
                category.Cards.AddRange([gains, losses]);
            }
        }
        else Add(backfill, "Backfill status", "Not applied", "No applied marker in this world at export time. Audit alone does not apply funds.");

        if (state.Live is { } ongoing)
        {
            bool applied = ongoing.Mode == "apply";
            Add(live, "Live mode", applied ? "Apply" : "Audit only", applied ? "Real account transfers." : "Proposals only; no balances changed.");
            Add(live, "Saved configuration", ongoing.Enabled ? "Enabled" : "Paused", $"Since year {ongoing.StartYear}; timer activity is not exported.");
            Add(live, "Positive estates processed", ongoing.Estates);
            Add(live, applied ? "Funds transferred" : "Proposed transfers", ongoing.Distributed);
            Add(live, applied ? "Funds retained on estates" : "Proposed retained funds", ongoing.Retained);
            Add(live, "Recent estate records", ongoing.Recent?.Count ?? 0, "Latest 100 at most; current mode only.");
            var journal = Card("inheritance_recent", applied ? "Recent Settled Estates" : "Recent Audit Proposals",
                "distributed amount within recent journal");
            foreach (var estate in (ongoing.Recent ?? []).OrderByDescending(e => e.Distributed)
                .ThenByDescending(e => e.DeathYear).ThenByDescending(e => e.DeathSeconds).ThenBy(e => e.HfId))
            {
                var entry = Figure(world, journal, estate.HfId, estate.Distributed);
                entry.Subtitle = $"Death year {estate.DeathYear}; estate {estate.EstateAmount:N0}; retained {estate.Retained:N0}";
                foreach (var recipient in estate.Recipients ?? [])
                    entry.Descriptions.Add(new FigureDescriptionDto(applied ? "Recipient" : "Proposed recipient",
                        $"{world.GetHistoricalFigure(recipient.HfId)?.Name ?? $"HF {recipient.HfId}"}: {recipient.Amount:N0}"));
            }
            category.Cards.Add(journal);
        }
        else Add(live, "Live status", "Not initialized", "No saved live inheritance configuration at export time.");
        return category;
    }

    private static RecordCardDto Card(string id, string title, string metric = "") =>
        new() { Id = id, Title = title, MetricName = metric, Icon = "mdi-family-tree" };

    private static void Add(RecordCardDto card, string name, long value, string? detail = null) =>
        Add(card, name, value.ToString("N0"), detail);

    private static void Add(RecordCardDto card, string name, string value, string? detail = null) =>
        card.Entries.Add(new RecordEntryDto { Id = card.Entries.Count, Rank = card.Entries.Count + 1, Name = name, Value = value, DetailText = detail });

    private static RecordEntryDto Figure(World world, RecordCardDto card, int id, long amount)
    {
        var hf = world.GetHistoricalFigure(id);
        var entry = new RecordEntryDto
        {
            Rank = card.Entries.Count + 1, Id = id, ObjectType = "hf", Name = hf?.Name ?? $"HF {id}",
            LinkHtml = hf?.ToLink() ?? "", NumericValue = amount, Value = amount.ToString("N0")
        };
        card.Entries.Add(entry);
        return entry;
    }
}
