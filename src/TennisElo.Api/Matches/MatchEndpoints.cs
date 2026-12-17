using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Http.HttpResults;
using TennisElo.Api.Common;
using TennisElo.Core.Tournaments;

namespace TennisElo.Api.Matches;

public static class MatchEndpoints
{
    public static void MapMatchEndpoints(this IEndpointRouteBuilder app)
    {
        var group = app.MapGroup("/matches").WithTags("Matches");

        group.MapGet("/", GetMatches)
            .WithSummary("List matches from the most recent tournament, optionally filtered by player, tournament, season and surface.")
            .WithDescription("Matches without a known surface are left out when filtering by surface.")
            .ProducesValidationProblem();
        group.MapGet("/{id:int}", GetMatch)
            .WithSummary("Get a match.");
    }

    private static async Task<Ok<PagedResponse<MatchResponse>>> GetMatches(
        MatchService service,
        CancellationToken cancellationToken,
        int? playerId = null,
        [MaxLength(50)] string? tournamentId = null,
        int? season = null,
        [EnumDataType(typeof(Surface))] Surface? surface = null,
        [Range(1, Paging.MaxPage)] int page = 1,
        [Range(1, Paging.MaxPageSize)] int pageSize = Paging.DefaultPageSize) =>
        TypedResults.Ok(await service.GetMatchesAsync(
            new MatchFilter(playerId, tournamentId, season, surface), page, pageSize, cancellationToken));

    private static async Task<Results<Ok<MatchResponse>, NotFound>> GetMatch(
        int id,
        MatchService service,
        CancellationToken cancellationToken) =>
        await service.GetMatchAsync(id, cancellationToken) is { } match
            ? TypedResults.Ok(match)
            : TypedResults.NotFound();
}
