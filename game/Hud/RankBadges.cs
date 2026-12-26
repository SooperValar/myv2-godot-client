using System;
using TheLastGate.State;

namespace TheLastGate.Hud;

public static class RankBadges
{
    private const int FirstBadge = 10;
    private const int LastBadge = 30;

    public static int Sprite(int points) => Math.Min(FirstBadge + Ranks.Number(points), LastBadge);
}
