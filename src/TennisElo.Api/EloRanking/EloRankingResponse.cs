using TennisElo.Api.Common;
using TennisElo.Core.Tournaments;

namespace TennisElo.Api.EloRanking;

/// <summary>A page of the ranking, with the date of the data it is based on.</summary>
/// <param name="Surface">Surface of the ranking. Null for the overall ranking.</param>
/// <param name="LatestTournamentDate">Start of the latest tournament used. Null when there is no rating.</param>
public record EloRankingResponse(
    Surface? Surface,
    DateOnly? LatestTournamentDate,
    IReadOnlyList<RankedPlayerResponse> Items,
    int Page,
    int PageSize,
    int TotalCount) : PagedResponse<RankedPlayerResponse>(Items, Page, PageSize, TotalCount);

/// <param name="Rank">Position in the requested list: it changes when inactive players are included.</param>
/// <param name="Rating">
/// Rating used to rank the players, with one decimal: the overall rating or, for a surface, the average of
/// the overall rating and the surface rating.
/// </param>
/// <param name="MatchesPlayed">Number of matches that count for Elo, on all surfaces.</param>
/// <param name="LastTournamentDate">Start of the tournament of the last counted match, on any surface.</param>
/// <param name="SurfaceDetails">The two ratings behind the average. Null in the overall ranking.</param>
public record RankedPlayerResponse(
    int Rank,
    int PlayerId,
    string? FirstName,
    string? LastName,
    string? CountryCode,
    double Rating,
    int MatchesPlayed,
    DateOnly LastTournamentDate,
    SurfaceDetailsResponse? SurfaceDetails);

/// <param name="SurfaceRating">Rating computed only from the matches on the surface.</param>
/// <param name="SurfaceMatchesPlayed">Number of counted matches on the surface. The fewer, the less reliable the rating.</param>
public record SurfaceDetailsResponse(double OverallRating, double SurfaceRating, int SurfaceMatchesPlayed);
