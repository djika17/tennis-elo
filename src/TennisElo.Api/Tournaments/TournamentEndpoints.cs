using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Http.HttpResults;
using TennisElo.Api.Common;
using TennisElo.Core.Tournaments;

namespace TennisElo.Api.Tournaments;

public static class TournamentEndpoints
{
    public static void MapTournamentEndpoints(this IEndpointRouteBuilder app)
    {
        var group = app.MapGroup("/tournaments").WithTags("Tournaments");

        group.MapGet("/", GetTournaments)
            .WithSummary("List tournament editions from the most recent, optionally filtered by name, season and level.")
            .WithDescription("In the source data, each Davis Cup tie between two countries is a separate tournament.")
            .ProducesValidationProblem();
        group.MapGet("/{id}", GetTournament)
            .WithSummary("Get a tournament edition.");
    }

    private static async Task<Ok<PagedResponse<TournamentResponse>>> GetTournaments(
        TournamentService service,
        CancellationToken cancellationToken,
        [MaxLength(100)] string? search = null,
        int? season = null,
        [EnumDataType(typeof(TournamentLevel))] TournamentLevel? level = null,
        [Range(1, Paging.MaxPage)] int page = 1,
        [Range(1, Paging.MaxPageSize)] int pageSize = Paging.DefaultPageSize) =>
        TypedResults.Ok(await service.GetTournamentsAsync(search, season, level, page, pageSize, cancellationToken));

    private static async Task<Results<Ok<TournamentResponse>, NotFound>> GetTournament(
        string id,
        TournamentService service,
        CancellationToken cancellationToken) =>
        await service.GetTournamentAsync(id, cancellationToken) is { } tournament
            ? TypedResults.Ok(tournament)
            : TypedResults.NotFound();
}
