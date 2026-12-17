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
            .WithSummary("List matches from the most recent tournament, optionally filtered by player, opponent, tournament, season and surface.")
            .WithDescription("Matches without a known surface are left out when filtering by surface.");
        group.MapGet("/{id:int}", GetMatch)
            .WithSummary("Get a match.");
    }

    private static async Task<Results<Ok<PagedResponse<MatchResponse>>, ValidationProblem>> GetMatches(
        MatchService service,
        CancellationToken cancellationToken,
        int? playerId = null,
        int? opponentId = null,
        [MaxLength(50)] string? tournamentId = null,
        int? season = null,
        [EnumDataType(typeof(Surface))] Surface? surface = null,
        [Range(1, Paging.MaxPage)] int page = 1,
        [Range(1, Paging.MaxPageSize)] int pageSize = Paging.DefaultPageSize)
    {
        if (opponentId is not null && (playerId is null || playerId == opponentId))
        {
            return TypedResults.ValidationProblem(new Dictionary<string, string[]>
            {
                [nameof(opponentId)] = ["opponentId requires a different playerId."]
            });
        }

        var filter = new MatchFilter(playerId, opponentId, tournamentId, season, surface);
        return TypedResults.Ok(await service.GetMatchesAsync(filter, page, pageSize, cancellationToken));
    }

    private static async Task<Results<Ok<MatchResponse>, NotFound>> GetMatch(
        int id,
        MatchService service,
        CancellationToken cancellationToken) =>
        await service.GetMatchAsync(id, cancellationToken) is { } match
            ? TypedResults.Ok(match)
            : TypedResults.NotFound();
}
