using GdUnit4;
using TheLastGate.Hud;
using static GdUnit4.Assertions;

namespace TheLastGate.GodotTests.Hud;

[TestSuite]
public class RankBadgesTests
{
    [TestCase(-1, 10)]
    [TestCase(0, 10)]
    [TestCase(49, 10)]
    [TestCase(50, 11)]
    [TestCase(850, 12)]
    [TestCase(766650, 19)]
    [TestCase(36133300, 30)]
    [TestCase(49014500, 30)]
    [TestCase(80977100, 30)]
    [TestCase(int.MaxValue, 30)]
    public void Sprite_IsTheBadgeForTheRank(int points, int sprite)
    {
        AssertThat(RankBadges.Sprite(points)).IsEqual(sprite);
    }
}
