namespace TennisElo.Core.Statistics;

/// <summary>Number of matches won and lost.</summary>
public record WinLossRecord(int Wins, int Losses)
{
    /// <summary>Share of matches won, from 0 to 1 with four decimals. Null when there is no match.</summary>
    public double? WinRate => Wins + Losses == 0 ? null : Math.Round((double)Wins / (Wins + Losses), 4);

    public static WinLossRecord Sum(IEnumerable<WinLossRecord> records) =>
        records.Aggregate(new WinLossRecord(0, 0), (a, b) => new WinLossRecord(a.Wins + b.Wins, a.Losses + b.Losses));
}
