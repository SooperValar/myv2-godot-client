using TheLastGate.State;

namespace TheLastGate.Tests;

public class RanksTests
{
    [Theory]
    [InlineData(0, "Private")]
    [InlineData(49, "Private")]
    [InlineData(50, "Private First Class")]
    [InlineData(850, "Lance Corporal")]
    [InlineData(766649, "Sergeant Major")]
    [InlineData(766650, "Second Lieutenant")]
    [InlineData(36133299, "Field Marshal")]
    [InlineData(36133300, "Knight")]
    [InlineData(80977099, "Earl")]
    [InlineData(80977100, "Warlord")]
    [InlineData(int.MaxValue, "Warlord")]
    [InlineData(-1, "Private")]
    public void Name_IsTheMyV2RankForTheTotalPoints(int points, string name)
    {
        Assert.Equal(name, Ranks.Name(points));
    }

    [Theory]
    [InlineData(-1, 0)]
    [InlineData(0, 0)]
    [InlineData(50, 1)]
    [InlineData(80977099, 22)]
    [InlineData(80977100, 23)]
    [InlineData(int.MaxValue, 23)]
    public void Number_CountsTheRanksPassed(int points, int number)
    {
        Assert.Equal(number, Ranks.Number(points));
    }

    [Theory]
    [InlineData(0, 0)]
    [InlineData(25, 0.5)]
    [InlineData(50, 0)]
    [InlineData(450, 0.5)]
    [InlineData(63000600, 0)]
    [InlineData(71988850, 0.5)]
    [InlineData(80977100, 1)]
    [InlineData(int.MaxValue, 1)]
    public void Progress_IsHowFarThePointsAreFromThisRankToTheNext(int points, double progress)
    {
        Assert.Equal(progress, Ranks.Progress(points), 6);
    }

    [Fact]
    public void Progress_TreatsNegativePointsAsNone()
    {
        Assert.Equal(0, Ranks.Progress(-1));
    }
}
