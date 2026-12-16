using TennisElo.Core.Players;
using TennisElo.Core.Tournaments;

namespace TennisElo.Core.Matches;

public class Match
{
    public int Id { get; init; }

    public required string TournamentId { get; init; }

    public Tournament? Tournament { get; init; }

    /// <summary>Number of the match in its tournament (match_num). Unique within a tournament.</summary>
    public required int MatchNumber { get; init; }

    public required Round Round { get; set; }

    public required int WinnerId { get; set; }

    public Player? Winner { get; init; }

    public required int LoserId { get; set; }

    public Player? Loser { get; init; }

    /// <summary>Score as written in the source, from the winner's point of view.</summary>
    public string? Score { get; set; }

    public required MatchOutcome Outcome { get; set; }

    /// <summary>Finished sets won by the winner. Null when the score could not be interpreted.</summary>
    public int? WinnerSets { get; set; }

    /// <summary>Finished sets won by the loser. Null when the score could not be interpreted.</summary>
    public int? LoserSets { get; set; }

    /// <summary>Maximum number of sets of the match.</summary>
    public required int BestOf { get; set; }

    public int? DurationMinutes { get; set; }

    public int? WinnerRank { get; set; }

    public int? LoserRank { get; set; }

    /// <summary>
    /// Whether the match is used to compute Elo ratings. Walkovers, abandoned matches and unknown
    /// outcomes never count. A retirement or a default counts only if at least one set was finished
    /// and the winner was not behind in sets; games of the unfinished set are ignored.
    /// </summary>
    public bool CountsForElo() => Outcome switch
    {
        MatchOutcome.Completed => true,
        MatchOutcome.Retired or MatchOutcome.Defaulted =>
            WinnerSets + LoserSets >= 1 && WinnerSets >= LoserSets,
        _ => false
    };
}
