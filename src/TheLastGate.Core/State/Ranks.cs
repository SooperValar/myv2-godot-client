using System;

namespace TheLastGate.State;

public static class Ranks
{
    // The MyV2 server's points2rank (helper.c), with the names its client shows.
    private static readonly int[] PointsNeeded =
    [
        50, 850, 4900, 17700, 48950, 113750, 233800, 438600, 766650, 1266650, 1998700, 3035500, 4463550, 6384350,
        8915600, 12192400, 16368450, 21617250, 28133300, 36133300, 49014500, 63000600, 80977100,
    ];

    private static readonly string[] Names =
    [
        "Private", "Private First Class", "Lance Corporal", "Corporal", "Sergeant", "Staff Sergeant",
        "Master Sergeant", "First Sergeant", "Sergeant Major", "Second Lieutenant", "First Lieutenant", "Captain",
        "Major", "Lieutenant Colonel", "Colonel", "Brigadier General", "Major General", "Lieutenant General",
        "General", "Field Marshal", "Knight", "Baron", "Earl", "Warlord",
    ];

    public static int Number(int points)
    {
        var rank = Array.FindIndex(PointsNeeded, needed => points < needed);
        return rank < 0 ? PointsNeeded.Length : rank;
    }

    public static string Name(int points) => Names[Number(points)];

    public static double Progress(int points)
    {
        var rank = Number(points);
        if (rank == PointsNeeded.Length)
        {
            return 1;
        }

        var start = rank == 0 ? 0 : PointsNeeded[rank - 1];
        return Math.Max(0, (double)(points - start) / (PointsNeeded[rank] - start));
    }
}
