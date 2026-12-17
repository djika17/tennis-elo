using System.Linq.Expressions;
using Microsoft.EntityFrameworkCore;
using TennisElo.Api.Common;
using TennisElo.Core.Matches;
using TennisElo.Infrastructure.Persistence;

namespace TennisElo.Api.Matches;

public class MatchService(TennisEloDbContext context)
{
    // EF Core turns the navigation properties into joins: one query, whatever the number of matches.
    private static readonly Expression<Func<Match, MatchResponse>> ToResponse = m => new MatchResponse(
        m.Id,
        new MatchTournamentResponse(
            m.Tournament!.Id,
            m.Tournament.Name,
            m.Tournament.Surface,
            m.Tournament.Level,
            m.Tournament.StartDate),
        m.Round,
        new MatchPlayerResponse(m.Winner!.Id, m.Winner.FirstName, m.Winner.LastName, m.WinnerRank),
        new MatchPlayerResponse(m.Loser!.Id, m.Loser.FirstName, m.Loser.LastName, m.LoserRank),
        m.Score,
        m.Outcome,
        m.BestOf,
        m.DurationMinutes);

    /// <summary>
    /// Returns the most recent tournaments first. Within a tournament the match number is only a good
    /// approximation of the playing order, because the source does not give the date of each match.
    /// </summary>
    public Task<PagedResponse<MatchResponse>> GetMatchesAsync(
        int? playerId,
        int page,
        int pageSize,
        CancellationToken cancellationToken)
    {
        IQueryable<Match> matches = context.Matches;

        if (playerId is not null)
        {
            matches = matches.Where(m => m.WinnerId == playerId || m.LoserId == playerId);
        }

        return matches
            .OrderByDescending(m => m.Tournament!.StartDate)
            .ThenBy(m => m.TournamentId)
            .ThenByDescending(m => m.MatchNumber)
            .Select(ToResponse)
            .ToPagedResponseAsync(page, pageSize, cancellationToken);
    }

    public Task<MatchResponse?> GetMatchAsync(int id, CancellationToken cancellationToken) =>
        context.Matches.Where(m => m.Id == id).Select(ToResponse).SingleOrDefaultAsync(cancellationToken);
}
