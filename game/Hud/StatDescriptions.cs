using System.Collections.Generic;
using TheLastGate.State;

namespace TheLastGate.Hud;

// The hover box of a line in the Offenses and Defenses lists. The client knows these texts, so nothing is asked for.
public static class StatDescriptions
{
    private const int NameFont = 10;
    private const int DividerFont = 9;
    private const int TextFont = 1;

    // Kept, because a tooltip rebuilds itself when it is given other lines.
    private static readonly Dictionary<string, IReadOnlyList<LogLine>> Texts = [];

    public static ItemTooltipRequest? For(MetaStat stat)
    {
        if (stat.Description.Length == 0)
        {
            return null;
        }

        if (!Texts.TryGetValue(stat.Name, out var lines))
        {
            lines = [new LogLine(stat.Name, NameFont), new LogLine("", DividerFont), new LogLine(stat.Description, TextFont)];
            Texts[stat.Name] = lines;
        }

        return new ItemTooltipRequest(lines, []);
    }
}
