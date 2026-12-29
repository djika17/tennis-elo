namespace TennisElo.Core.Elo;

/// <summary>A player is active if they played during the last 52 weeks of data, on any surface.</summary>
public static class PlayerActivity
{
    private const int ActiveDays = 52 * 7;

    /// <summary>
    /// Oldest last tournament of an active player. The data is not live: activity is measured from its latest
    /// tournament, not from today.
    /// </summary>
    public static DateOnly GetActiveSince(DateOnly latestTournamentDate) => latestTournamentDate.AddDays(-ActiveDays);
}
