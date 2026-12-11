using System.Text.Json;
using LegendsViewer.Backend.Legends.Various;
using LegendsViewer.Backend.Legends.WorldObjects;

namespace LegendsViewer.Backend.Tests.Legends;

[TestClass]
public class WealthImportTests
{
    [TestMethod]
    public void MissingZeroNegativeAndPositiveAreDistinct()
    {
        var a = new HistoricalFigure { Id = 1 };
        var b = new HistoricalFigure { Id = 2 };
        var c = new HistoricalFigure { Id = 3 };
        var d = new HistoricalFigure { Id = 4 };
        var e = new Entity { Id = 1 };
        Assert.AreEqual((0, 0), WealthImport.Apply("{}", [a, b, c, d], [e]));
        Assert.AreEqual((3, 1), WealthImport.Apply("""
            {"personal_accounts":[{"hf_id":1,"balance":0},{"hf_id":2,"balance":-12},{"hf_id":3,"balance":500}],
             "entity_accounts":[{"entity_id":1,"balance":700}]}
            """, [a, b, c, d], [e]));
        Assert.AreEqual(0, a.AccountBalance!.Value);
        Assert.AreEqual(-12, b.AccountBalance!.Value);
        Assert.AreEqual(500, c.AccountBalance!.Value);
        Assert.IsNull(d.AccountBalance);
        Assert.AreEqual(700, e.AccountBalance!.Value);
    }

    [TestMethod]
    public void RejectsDuplicateOrMissingBalancesBeforeMutation()
    {
        var a = new HistoricalFigure { Id = 1 };
        Assert.ThrowsException<JsonException>(() => WealthImport.Apply("""
            {"personal_accounts":[{"hf_id":1,"balance":3}],"entity_accounts":[{"entity_id":2}]}
            """, [a], []));
        Assert.IsNull(a.AccountBalance);
        Assert.ThrowsException<JsonException>(() => WealthImport.Apply("""
            {"personal_accounts":[{"hf_id":1,"balance":3},{"hf_id":1,"balance":4}]}
            """, [a], []));
        Assert.IsNull(a.AccountBalance);
    }
}
