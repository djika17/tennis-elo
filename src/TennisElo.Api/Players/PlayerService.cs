using System.Linq.Expressions;
using Microsoft.EntityFrameworkCore;
using TennisElo.Api.Common;
using TennisElo.Core.Players;
using TennisElo.Infrastructure.Persistence;

namespace TennisElo.Api.Players;

public class PlayerService(TennisEloDbContext context)
{
    // An expression, not a method: EF Core translates it to SQL and reads only these columns.
    private static readonly Expression<Func<Player, PlayerResponse>> ToResponse = p =>
        new PlayerResponse(p.Id, p.FirstName, p.LastName, p.Hand, p.BirthDate, p.CountryCode, p.HeightCm);

    public Task<PagedResponse<PlayerResponse>> GetPlayersAsync(
        string? search,
        int page,
        int pageSize,
        CancellationToken cancellationToken)
    {
        IQueryable<Player> players = context.Players;

        if (!string.IsNullOrWhiteSpace(search))
        {
            var pattern = $"%{EscapeLikePattern(search.Trim())}%";
            players = players.Where(p =>
                EF.Functions.ILike((p.FirstName ?? "") + " " + (p.LastName ?? ""), pattern, @"\"));
        }

        return players
            .OrderBy(p => p.LastName)
            .ThenBy(p => p.FirstName)
            .ThenBy(p => p.Id)
            .Select(ToResponse)
            .ToPagedResponseAsync(page, pageSize, cancellationToken);
    }

    public Task<PlayerResponse?> GetPlayerAsync(int id, CancellationToken cancellationToken) =>
        context.Players.Where(p => p.Id == id).Select(ToResponse).SingleOrDefaultAsync(cancellationToken);

    /// <summary>Makes % and _ ordinary characters instead of LIKE wildcards.</summary>
    private static string EscapeLikePattern(string value) =>
        value.Replace(@"\", @"\\").Replace("%", @"\%").Replace("_", @"\_");
}
