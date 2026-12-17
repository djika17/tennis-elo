using TennisElo.Core.Tournaments;

namespace TennisElo.Api.Matches;

/// <summary>Criteria to list matches. They are combined, and a null criterion is ignored.</summary>
public record MatchFilter(
    int? PlayerId,
    int? OpponentId,
    string? TournamentId,
    int? Season,
    Surface? Surface);
