using TheLastGate.State;

namespace TheLastGate.Tests;

public class MyV2MetaStatsTests
{
    [Fact]
    public void Terminology_NamesHitAndParryScoreWhereTheHudReadsThem()
    {
        var stats = new Terminology().MetaStats;

        Assert.Equal("Hit Score", stats[5].Name);
        Assert.Equal("Parry Score", stats[6].Name);
    }

    [Fact]
    public void Fill_GivesRegenInHundredthsPerSecond()
    {
        var regen = new Terminology().MetaStats[50];

        Assert.Equal("Health Regen Rate", regen.Name);
        Assert.Equal("/s", regen.Affix);
        Assert.NotEqual(0, regen.Flag);
    }

    [Fact]
    public void Slots_ListEachListInOrder()
    {
        Assert.Equal(
            [7, 31, 32, 8, 9, 10, 11, 12, 13, 14, 15, 16, 36, 17, 18, 33, 34, 35, 19, 20, 21, 22, 23, 24, 25, 26, 27, 28, 29, 30],
            MyV2MetaStats.OffenseSlots);
        Assert.Equal(
            [48, 49, 59, 60, 61, 62, 63, 50, 51, 52, 64, 65, 66, 53, 54, 55, 56, 57, 58],
            MyV2MetaStats.DefenseSlots);
    }

    [Fact]
    public void Fill_NamesTheThreeSpeeds()
    {
        var stats = new Terminology().MetaStats;

        Assert.Equal("Attack Speed", stats[3].Name);
        Assert.Equal("Cast Speed", stats[30].Name);
        Assert.Equal("Move Speed", stats[57].Name);
        Assert.Equal("Speed", stats[58].Name);
        Assert.Equal("/s", stats[57].Affix);
        Assert.Equal(0, stats[58].Flag);
    }

    [Fact]
    public void Fill_NamesAttunementOutsideBothLists()
    {
        Assert.Equal("Attunement", new Terminology().MetaStats[MyV2MetaStats.LastTopSlot].Name);
        Assert.DoesNotContain(MyV2MetaStats.LastTopSlot, MyV2MetaStats.OffenseSlots);
        Assert.DoesNotContain(MyV2MetaStats.LastTopSlot, MyV2MetaStats.DefenseSlots);
    }

    [Fact]
    public void Fill_KeepsEveryNameShortEnoughForItsRow()
    {
        Assert.All(new Terminology().MetaStats, stat => Assert.InRange(stat.Name.Length, 0, 20));
    }

    [Fact]
    public void Fill_GivesHeadingsNoNumber()
    {
        var heading = new Terminology().MetaStats[7];

        Assert.Equal("  Passive Stats:", heading.Name);
        Assert.Equal("", MetaStat.ValueText(65535, heading.Flag != 0));
    }
}
