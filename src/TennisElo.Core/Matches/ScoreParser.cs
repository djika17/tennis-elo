using System.Text.RegularExpressions;

namespace TennisElo.Core.Matches;

/// <summary>Reads scores as written in Jeff Sackmann's dataset, for example "6-4 3-6 2-1 RET".</summary>
public static partial class ScoreParser
{
    // Text found at the end of a score when the match did not end normally.
    private static readonly (string Text, MatchOutcome Outcome)[] Markers =
    [
        ("W/O", MatchOutcome.Walkover),
        ("Walkover", MatchOutcome.Walkover),
        ("RET", MatchOutcome.Retired),
        ("DEF", MatchOutcome.Defaulted),
        ("Def.", MatchOutcome.Defaulted),
        ("Default", MatchOutcome.Defaulted),
        ("ABD", MatchOutcome.Abandoned),
        ("Played and abandoned", MatchOutcome.Abandoned),
        ("Played and unfinished", MatchOutcome.Abandoned)
    ];

    private static readonly ParsedScore Unknown = new(MatchOutcome.Unknown, null, null);

    public static ParsedScore Parse(string? score)
    {
        var text = score?.Trim() ?? "";
        var outcome = MatchOutcome.Completed;

        foreach (var marker in Markers)
        {
            if (text.EndsWith(marker.Text, StringComparison.OrdinalIgnoreCase))
            {
                outcome = marker.Outcome;
                text = text[..^marker.Text.Length];
                break;
            }
        }

        if (outcome == MatchOutcome.Walkover)
        {
            return new ParsedScore(outcome, null, null);
        }

        var sets = text.Split(' ', StringSplitOptions.RemoveEmptyEntries);
        var winnerSets = 0;
        var loserSets = 0;

        for (var i = 0; i < sets.Length; i++)
        {
            var match = SetPattern().Match(sets[i]);
            if (!match.Success)
            {
                return Unreadable(outcome);
            }

            var winnerGames = int.Parse(match.Groups[1].Value);
            var loserGames = int.Parse(match.Groups[2].Value);

            // Only the last set of an interrupted match can be unfinished.
            var mayBeUnfinished = outcome != MatchOutcome.Completed && i == sets.Length - 1;
            if (mayBeUnfinished && !IsFinished(winnerGames, loserGames))
            {
                continue;
            }

            if (winnerGames == loserGames)
            {
                return Unreadable(outcome);
            }

            if (winnerGames > loserGames)
            {
                winnerSets++;
            }
            else
            {
                loserSets++;
            }
        }

        return outcome == MatchOutcome.Completed && sets.Length == 0
            ? Unknown
            : new ParsedScore(outcome, winnerSets, loserSets);
    }

    /// <summary>A retirement with an unreadable score is still a retirement, but its sets are not known.</summary>
    private static ParsedScore Unreadable(MatchOutcome outcome) =>
        outcome == MatchOutcome.Completed ? Unknown : new ParsedScore(outcome, null, null);

    private static bool IsFinished(int winnerGames, int loserGames)
    {
        var most = Math.Max(winnerGames, loserGames);
        var least = Math.Min(winnerGames, loserGames);
        return (most >= 6 && most - least >= 2) || (most == 7 && least == 6);
    }

    // "6-4", "7-6(5)" or "[10-8]" for a match tie-break.
    [GeneratedRegex(@"^\[?(\d{1,3})-(\d{1,3})\]?(?:\(\d+\))?$")]
    private static partial Regex SetPattern();
}
