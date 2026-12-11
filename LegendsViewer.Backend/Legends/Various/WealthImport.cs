using System.Text.Json;
using LegendsViewer.Backend.Legends.WorldObjects;

namespace LegendsViewer.Backend.Legends.Various;

public static class WealthImport
{
    public static (int Personal, int Entities) Apply(string json, IEnumerable<HistoricalFigure> figures, IEnumerable<Entity> entities,
        Func<int, string?>? siteName = null, Func<int, string?>? entityName = null)
    {
        using var doc = JsonDocument.Parse(json);
        // Validate both collections before assigning any data. Older sidecars omit them.
        var personal = Read(doc.RootElement, "personal_accounts", "hf_id");
        var organizations = Read(doc.RootElement, "entity_accounts", "entity_id");
        var affiliations = new Dictionary<int, int>();
        if (doc.RootElement.TryGetProperty("personal_accounts", out var rows))
            foreach (var row in rows.EnumerateArray())
                if (row.TryGetProperty("civ_id", out var civ))
                {
                    if (civ.ValueKind != JsonValueKind.Number || !civ.TryGetInt32(out int id))
                        throw new JsonException("Invalid account civilization ID.");
                    affiliations.Add(row.GetProperty("hf_id").GetInt32(), id);
                }
        var transactions = MoneyHistory.Read(doc.RootElement);
        int people = 0, groups = 0;
        foreach (var figure in figures)
            if (personal.TryGetValue(figure.Id, out int balance))
            {
                figure.AccountBalance = balance;
                if (affiliations.TryGetValue(figure.Id, out int civId)) figure.AccountCivilizationId = civId;
                people++;
            }
        foreach (var entity in entities)
            if (organizations.TryGetValue(entity.Id, out int balance))
            {
                entity.AccountBalance = balance;
                groups++;
            }
        MoneyHistory.Apply(transactions, figures, siteName, entityName);
        return (people, groups);
    }

    private static Dictionary<int, int> Read(JsonElement root, string property, string idName)
    {
        var result = new Dictionary<int, int>();
        if (!root.TryGetProperty(property, out var entries)) return result;
        if (entries.ValueKind != JsonValueKind.Array) throw new JsonException($"Invalid {property} array.");
        foreach (var entry in entries.EnumerateArray())
        {
            if (entry.ValueKind != JsonValueKind.Object ||
                !entry.TryGetProperty(idName, out var id) || id.ValueKind != JsonValueKind.Number ||
                !id.TryGetInt32(out int key) || key < 0 ||
                !entry.TryGetProperty("balance", out var raw) || raw.ValueKind != JsonValueKind.Number ||
                !raw.TryGetInt32(out int balance) || !result.TryAdd(key, balance))
                throw new JsonException($"Invalid or duplicate entry in {property}.");
        }
        return result;
    }
}
