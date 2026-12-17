using TennisElo.Core.Matches;
using TennisElo.Core.Tournaments;

namespace TennisElo.Api.Matches;

public record MatchResponse(
    int Id,
    MatchTournamentResponse Tournament,
    Round Round,
    MatchPlayerResponse Winner,
    MatchPlayerResponse Loser,
    string? Score,
    MatchOutcome Outcome,
    int BestOf,
    int? DurationMinutes);

/// <summary>The start date is the one of the tournament: the source has no date per match.</summary>
public record MatchTournamentResponse(
    string Id,
    string Name,
    int Season,
    Surface? Surface,
    TournamentLevel Level,
    DateOnly StartDate);

/// <summary>A player of a match, with the ATP ranking at that time.</summary>
public record MatchPlayerResponse(int Id, string? FirstName, string? LastName, int? Rank);
