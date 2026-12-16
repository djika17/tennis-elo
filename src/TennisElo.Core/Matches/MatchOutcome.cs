namespace TennisElo.Core.Matches;

/// <summary>How a match ended.</summary>
public enum MatchOutcome
{
    /// <summary>The score could not be interpreted.</summary>
    Unknown,

    Completed,

    /// <summary>The loser withdrew before the match started.</summary>
    Walkover,

    /// <summary>The loser stopped playing during the match.</summary>
    Retired,

    /// <summary>The loser was disqualified.</summary>
    Defaulted,

    /// <summary>The match was interrupted and never finished.</summary>
    Abandoned
}
