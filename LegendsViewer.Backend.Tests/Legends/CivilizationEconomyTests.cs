using LegendsViewer.Backend.Legends.Various;
using LegendsViewer.Backend.Legends.WorldObjects;

namespace LegendsViewer.Backend.Tests.Legends;

[TestClass]
public class CivilizationEconomyTests
{
    [TestMethod]
    public void StockIncludesSignedLivingBalancesAndExcludesMissingAndDead()
    {
        var a = new HistoricalFigure { Id = 1, AccountBalance = 100 };
        var b = new HistoricalFigure { Id = 2, AccountBalance = -20 };
        var c = new HistoricalFigure { Id = 3, AccountBalance = 0 };
        var d = new HistoricalFigure { Id = 4 };
        var dead = new HistoricalFigure { Id = 5, AccountBalance = 1000, DeathYear = 10 };
        var result = CivilizationEconomyAnalysis.Summarize([a, b, c, d, dead, a]);
        Assert.AreEqual(4, result.LivingFigures);
        Assert.AreEqual(3, result.KnownAccounts);
        Assert.AreEqual(80L, result.TotalWealth!.Value);
        Assert.AreEqual(80d / 3d, result.WealthPerKnownFigure!.Value);
        Assert.IsNull(CivilizationEconomyAnalysis.Summarize([d]).TotalWealth);
    }

    [TestMethod]
    public void NativeAffiliationAndSignedTransactionHistoryAreImported()
    {
        var hf = new HistoricalFigure { Id = 1 };
        WealthImport.Apply("""
            {"personal_accounts":[{"hf_id":1,"balance":100,"civ_id":42}],
             "money_events_available":true,"money_events":[
              {"event_id":1,"hf_id":1,"year":10,"kind":"trade","delta":500,"source_site_id":2},
              {"event_id":2,"hf_id":1,"year":11,"kind":"trade","delta":-30},
              {"event_id":3,"hf_id":1,"year":12,"kind":"gambling","delta":-25}]}
            """, [hf], []);
        Assert.AreEqual(42, hf.AccountCivilizationId!.Value);
        Assert.AreEqual(500L, hf.MoneyHistory!.TradeGains);
        Assert.AreEqual(30L, hf.MoneyHistory.TradeLosses);
        Assert.AreEqual(25L, hf.MoneyHistory.GamblingLosses);
        Assert.AreEqual(100, hf.AccountBalance!.Value);
    }
}
