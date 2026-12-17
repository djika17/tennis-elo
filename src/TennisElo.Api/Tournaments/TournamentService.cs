using System.Linq.Expressions;
using Microsoft.EntityFrameworkCore;
using TennisElo.Api.Common;
using TennisElo.Core.Tournaments;
using TennisElo.Infrastructure.Persistence;

namespace TennisElo.Api.Tournaments;

public class TournamentService(TennisEloDbContext context)
{
    private static readonly Expression<Func<Tournament, TournamentResponse>> ToResponse = t =>
        new TournamentResponse(t.Id, t.Name, t.Season, t.Surface, t.Level, t.StartDate, t.DrawSize);

    public Task<PagedResponse<TournamentResponse>> GetTournamentsAsync(
        string? search,
        int? season,
        TournamentLevel? level,
        int page,
        int pageSize,
        CancellationToken cancellationToken)
    {
        IQueryable<Tournament> tournaments = context.Tournaments;

        if (!string.IsNullOrWhiteSpace(search))
        {
            var pattern = LikePattern.Contains(search);
            tournaments = tournaments.Where(t => EF.Functions.ILike(t.Name, pattern, LikePattern.EscapeCharacter));
        }

        if (season is not null)
        {
            tournaments = tournaments.Where(t => t.Season == season);
        }

        if (level is not null)
        {
            tournaments = tournaments.Where(t => t.Level == level);
        }

        return tournaments
            .OrderByDescending(t => t.StartDate)
            .ThenBy(t => t.Name)
            .ThenBy(t => t.Id)
            .Select(ToResponse)
            .ToPagedResponseAsync(page, pageSize, cancellationToken);
    }

    public Task<TournamentResponse?> GetTournamentAsync(string id, CancellationToken cancellationToken) =>
        context.Tournaments.Where(t => t.Id == id).Select(ToResponse).SingleOrDefaultAsync(cancellationToken);
}
