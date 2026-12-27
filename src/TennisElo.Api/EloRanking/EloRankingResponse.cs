using TennisElo.Api.Common;

namespace TennisElo.Api.EloRanking;

/// <summary>A page of the ranking, with the date of the data it is based on.</summary>
/// <param name="LatestTournamentDate">Start of the latest tournament used. Null when there is no rating.</param>
public record EloRankingResponse(
    DateOnly? LatestTournamentDate,
    IReadOnlyList<RankedPlayerResponse> Items,
    int Page,
    int PageSize,
    int TotalCount) : PagedResponse<RankedPlayerResponse>(Items, Page, PageSize, TotalCount);

/// <param name="Rank">Position in the requested list: it changes when inactive players are included.</param>
/// <param name="Rating">Elo rating with one decimal.</param>
/// <param name="MatchesPlayed">Number of matches that count for Elo, not of all matches.</param>
/// <param name="LastTournamentDate">Start of the tournament of the last counted match.</param>
public record RankedPlayerResponse(
    int Rank,
    int PlayerId,
    string? FirstName,
    string? LastName,
    string? CountryCode,
    double Rating,
    int MatchesPlayed,
    DateOnly LastTournamentDate);
