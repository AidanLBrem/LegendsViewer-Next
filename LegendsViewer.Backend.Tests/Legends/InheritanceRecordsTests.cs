using System.Text.Json;
using LegendsViewer.Backend.Legends.Various;

namespace LegendsViewer.Backend.Tests.Legends;

[TestClass]
public class InheritanceRecordsTests
{
    [TestMethod]
    public void DistinguishesOldExporterFromNoAppliedBackfill()
    {
        Assert.IsNull(InheritanceRecords.Read("{}"));
        var snapshot = InheritanceRecords.Read("""{"inheritance":{"version":1}}""");
        Assert.IsNotNull(snapshot);
        Assert.IsNull(snapshot.Backfill);
        Assert.IsNull(snapshot.Live);
    }

    [TestMethod]
    public void ReadsExistingBackfillMarkerWithoutIndividualTransfers()
    {
        var snapshot = InheritanceRecords.Read("""
            {"inheritance":{"version":1,"backfill":{"version":1,"year":201,"stats":{
            "positive_estates":2,"transfers":2,"gross_hops":230,"final_living":130,
            "dead_decrease":130,"dead_increase":0,"changes":3,"living_recipients":1,"inferred_spouses":0}}}}
            """);
        Assert.IsNotNull(snapshot?.Backfill);
        Assert.AreEqual(130L, snapshot.Backfill.Stats.FinalLiving);
        Assert.AreEqual(230L, snapshot.Backfill.Stats.GrossHops);
        Assert.IsNull(snapshot.Backfill.AccountChanges);
    }

    [TestMethod]
    public void ZeroTransferAppliedMarkerIsNotMissing()
    {
        var snapshot = InheritanceRecords.Read("""
            {"inheritance":{"version":1,"backfill":{"version":1,"year":201,"stats":{
            "positive_estates":5,"transfers":0,"gross_hops":0,"final_living":0,
            "dead_decrease":0,"dead_increase":0,"changes":0,"living_recipients":0,"inferred_spouses":0}}}}
            """);
        Assert.IsNotNull(snapshot?.Backfill);
        Assert.AreEqual(0L, snapshot.Backfill.Stats.Transfers);
    }

    [TestMethod]
    public void ReadsAuditJournalWithoutTreatingItAsApply()
    {
        var snapshot = InheritanceRecords.Read("""
            {"inheritance":{"version":1,"live":{"version":1,"mode":"audit","enabled":false,
            "start_year":201,"estates":2,"distributed":75,"retained":25,
            "recent":[{"hf_id":1,"death_year":202,"death_seconds":1,"estate_amount":100,
            "distributed":75,"retained":25,"recipients":[{"hf_id":2,"amount":75}]}]}}}
            """);
        Assert.IsNotNull(snapshot?.Live);
        Assert.AreEqual("audit", snapshot.Live.Mode);
        Assert.IsFalse(snapshot.Live.Enabled);
        Assert.AreEqual(75L, snapshot.Live.Recent![0].Recipients![0].Amount);
    }

    [TestMethod]
    public void RejectsUnbalancedTotalsAndUnknownVersion()
    {
        Assert.ThrowsException<JsonException>(() => InheritanceRecords.Read("""
            {"inheritance":{"version":1,"backfill":{"version":1,"year":201,"stats":{
            "positive_estates":2,"transfers":2,"gross_hops":230,"final_living":131,
            "dead_decrease":130,"dead_increase":0,"changes":3,"living_recipients":1,"inferred_spouses":0}}}}
            """));
        Assert.ThrowsException<JsonException>(() => InheritanceRecords.Read("""{"inheritance":{"version":2}}"""));
        Assert.ThrowsException<JsonException>(() => InheritanceRecords.Read("""
            {"inheritance":{"version":1,"live":{"version":1,"mode":"apply","enabled":true,
            "start_year":201,"estates":1,"distributed":75,"retained":25,
            "recent":[{"hf_id":1,"death_year":202,"death_seconds":1,"estate_amount":100,
            "distributed":75,"retained":25,"recipients":[{"hf_id":2,"amount":74}]}]}}}
            """));
    }
}
