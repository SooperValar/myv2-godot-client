using System.Globalization;
using GdUnit4;
using TheLastGate.Clock;
using TheLastGate.Hud;
using static GdUnit4.Assertions;

namespace TheLastGate.GodotTests.Hud;

[TestSuite]
public class GameClockTextTests
{
    private static readonly DateTime HalfPastTwo = new(2026, 12, 1, 14, 30, 0);

    [TestCase]
    public void Time_ShowsHourMinuteDayAndMonth() =>
        AssertThat(GameClockText.Time(new GameTime(52, 30, 14 * GameTime.TicksPerHour + 5 * GameTime.TicksPerMinute)))
            .IsEqual("14:05 Day 3, Month 2");

    [TestCase]
    public void Time_PadsTheHour() =>
        AssertThat(GameClockText.Time(new GameTime(52, 0, 9 * GameTime.TicksPerHour)))
            .IsEqual("09:00 Day 1, Month 1");

    [TestCase]
    public void Moon_OnTheFullMoon() =>
        AssertThat(GameClockText.Moon(new GameTime(52, 14, 0))).IsEqual("Good Moon today");

    [TestCase]
    public void Moon_OnTheNewMoon() =>
        AssertThat(GameClockText.Moon(new GameTime(52, 28, 0))).IsEqual("Bad Moon today");

    [TestCase]
    public void Moon_CountsDays() =>
        AssertThat(GameClockText.Moon(new GameTime(52, 2, 0))).IsEqual("Good Moon in 12 days");

    [TestCase]
    public void Moon_OneDayIsSingular() =>
        AssertThat(GameClockText.Moon(new GameTime(52, 27, 0))).IsEqual("Bad Moon in 1 day");

    [TestCase]
    public void MoonTooltip_CountsDownInRealTime() =>
        AssertThat(FirstLine(new GameTime(52, 2, 60000))).IsEqual("Good Moon in 15 h 4 min (at 05:34)");

    [TestCase]
    public void MoonTooltip_OnAMoonDay_ShowsTimeLeft() =>
        AssertThat(FirstLine(new GameTime(52, 14, 60000))).IsEqual("Good Moon ends in 24 min (at 14:54)");

    [TestCase]
    public void MoonTooltip_UnderAnHour() =>
        AssertThat(FirstLine(new GameTime(52, 14, GameTime.TicksPerDay - 42 * 60 * GameTime.TicksPerSecond)))
            .IsEqual("Good Moon ends in 42 min (at 15:12)");

    [TestCase]
    public void MoonTooltip_UnderAMinute() =>
        AssertThat(FirstLine(new GameTime(52, 28, GameTime.TicksPerDay - GameTime.TicksPerMinute)))
            .IsEqual("Bad Moon ends in less than a minute");

    [TestCase]
    public void MoonTooltip_NamesTheFullMoonsBonuses() =>
        AssertThat(BonusLines(new GameTime(52, 2, 0))).ContainsExactly("Spells 15% stronger", "Regeneration doubled");

    [TestCase]
    public void MoonTooltip_NamesTheNewMoonsBonuses() =>
        AssertThat(BonusLines(new GameTime(52, 28, 0))).ContainsExactly("Spells 15% weaker", "Regeneration halved");

    private static string[] Lines(GameTime time) =>
        GameClockText.MoonTooltip(time, HalfPastTwo, CultureInfo.InvariantCulture).Split('\n');

    private static string FirstLine(GameTime time) => Lines(time)[0];

    private static string[] BonusLines(GameTime time) => Lines(time)[1..];
}
