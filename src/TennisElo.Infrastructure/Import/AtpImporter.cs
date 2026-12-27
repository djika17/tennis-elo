using System.Text.RegularExpressions;
using Microsoft.EntityFrameworkCore;
using TennisElo.Core.Matches;
using TennisElo.Core.Players;
using TennisElo.Core.Tournaments;
using TennisElo.Infrastructure.Persistence;
using Match = TennisElo.Core.Matches.Match;

namespace TennisElo.Infrastructure.Import;

/// <summary>
/// Imports ATP singles matches from Jeff Sackmann's CSV files: main tour, qualifying and Challengers.
/// Rows are found by their source key, then added or updated, so the import can run again safely.
/// </summary>
public partial class AtpImporter(TennisEloDbContext context)
{
    /// <summary>Placeholder used by the source when a player is not known.</summary>
    private const int UnknownPlayerId = 199999;

    public async Task<ImportResult> ImportAsync(
        string directory,
        Action<string>? reportProgress = null,
        CancellationToken cancellationToken = default)
    {
        var matchFiles = FindMatchFiles(directory);
        var playerRows = CsvFile.Read<PlayerRow>(Path.Combine(directory, "atp_players.csv"))
            .ToDictionary(p => p.Row.Id, p => p.Row);

        var total = new ImportResult(new(0, 0), new(0, 0), new(0, 0), 0);
        foreach (var file in matchFiles)
        {
            var result = await ImportFileAsync(file, playerRows, cancellationToken);
            total = Sum(total, result);
            reportProgress?.Invoke($"{Path.GetFileName(file)}: {result.Matches.Added} added, {result.Matches.Updated} updated");
        }

        return total;
    }

    private async Task<ImportResult> ImportFileAsync(
        string file,
        Dictionary<int, PlayerRow> playerRows,
        CancellationToken cancellationToken)
    {
        var allRows = CsvFile.Read<MatchRow>(file);
        var rows = allRows.Where(r => HasTwoKnownPlayers(r.Row)).ToList();

        // Load what already exists in a few queries instead of one query per row.
        var tournamentIds = rows.Select(r => r.Row.TournamentId).Distinct().ToList();
        var playerIds = rows.SelectMany(r => new[] { r.Row.WinnerId, r.Row.LoserId }).Distinct().ToList();

        var tournaments = await context.Tournaments
            .Where(t => tournamentIds.Contains(t.Id))
            .ToDictionaryAsync(t => t.Id, cancellationToken);
        var players = await context.Players
            .Where(p => playerIds.Contains(p.Id))
            .ToDictionaryAsync(p => p.Id, cancellationToken);
        var matches = await context.Matches
            .Where(m => tournamentIds.Contains(m.TournamentId))
            .ToDictionaryAsync(m => (m.TournamentId, m.MatchNumber), cancellationToken);

        foreach (var playerId in playerIds)
        {
            if (!playerRows.TryGetValue(playerId, out var playerRow))
            {
                throw new ImportException($"{Path.GetFileName(file)}: player {playerId} is missing from atp_players.csv.");
            }

            SavePlayer(playerRow, players);
        }

        foreach (var (line, row) in rows)
        {
            try
            {
                SaveTournament(row, tournaments);
                SaveMatch(row, matches);
            }
            catch (FormatException exception)
            {
                throw new ImportException($"{Path.GetFileName(file)}, line {line}: {exception.Message}", exception);
            }
        }

        var result = new ImportResult(
            CountChanges<Player>(),
            CountChanges<Tournament>(),
            CountChanges<Match>(),
            allRows.Count - rows.Count);

        // SaveChanges runs in a single transaction: a file is imported completely or not at all.
        await context.SaveChangesAsync(cancellationToken);
        context.ChangeTracker.Clear();

        return result;
    }

    /// <summary>A few rows of the source have an unknown player, or the same player on both sides.</summary>
    private static bool HasTwoKnownPlayers(MatchRow row) =>
        row.WinnerId != UnknownPlayerId && row.LoserId != UnknownPlayerId && row.WinnerId != row.LoserId;

    private void SavePlayer(PlayerRow row, Dictionary<int, Player> players)
    {
        if (!players.TryGetValue(row.Id, out var player))
        {
            player = new Player { Id = row.Id };
            players.Add(row.Id, player);
            context.Players.Add(player);
        }

        player.FirstName = SourceCodes.NullIfEmpty(row.FirstName);
        player.LastName = SourceCodes.NullIfEmpty(row.LastName);
        player.Hand = SourceCodes.ParseHand(row.Hand);
        player.BirthDate = SourceCodes.ParseDate(row.BirthDate);
        player.CountryCode = SourceCodes.NullIfEmpty(row.CountryCode);
        player.HeightCm = SourceCodes.ParseHeight(row.Height);
    }

    private void SaveTournament(MatchRow row, Dictionary<string, Tournament> tournaments)
    {
        var level = SourceCodes.ParseLevel(row.Level, row.TournamentName);
        var startDate = SourceCodes.ParseTournamentDate(row.StartDate);

        if (!tournaments.TryGetValue(row.TournamentId, out var tournament))
        {
            tournament = new Tournament
            {
                Id = row.TournamentId,
                Name = row.TournamentName,
                Season = SourceCodes.ParseSeason(row.TournamentId),
                Level = level,
                StartDate = startDate
            };
            tournaments.Add(row.TournamentId, tournament);
            context.Tournaments.Add(tournament);
        }

        tournament.Name = row.TournamentName;
        tournament.Level = level;
        tournament.StartDate = startDate;
        tournament.Surface = SourceCodes.ParseSurface(row.Surface);
        tournament.DrawSize = row.DrawSize;
    }

    private void SaveMatch(MatchRow row, Dictionary<(string, int), Match> matches)
    {
        var round = SourceCodes.ParseRound(row.Round);
        var score = ScoreParser.Parse(row.Score);

        if (!matches.TryGetValue((row.TournamentId, row.MatchNumber), out var match))
        {
            match = new Match
            {
                TournamentId = row.TournamentId,
                MatchNumber = row.MatchNumber,
                Round = round,
                WinnerId = row.WinnerId,
                LoserId = row.LoserId,
                Outcome = score.Outcome,
                BestOf = row.BestOf
            };
            matches.Add((row.TournamentId, row.MatchNumber), match);
            context.Matches.Add(match);
        }

        match.Round = round;
        match.WinnerId = row.WinnerId;
        match.LoserId = row.LoserId;
        match.Score = SourceCodes.NullIfEmpty(row.Score);
        match.Outcome = score.Outcome;
        match.WinnerSets = score.WinnerSets;
        match.LoserSets = score.LoserSets;
        match.BestOf = row.BestOf;
        match.DurationMinutes = row.Minutes;
        match.WinnerRank = row.WinnerRank;
        match.LoserRank = row.LoserRank;
    }

    /// <summary>EF Core compares each entity with its loaded values, so unchanged rows are not counted.</summary>
    private EntityCounts CountChanges<T>() where T : class
    {
        var states = context.ChangeTracker.Entries<T>().Select(e => e.State).ToList();
        return new EntityCounts(
            states.Count(s => s == EntityState.Added),
            states.Count(s => s == EntityState.Modified));
    }

    private static List<string> FindMatchFiles(string directory)
    {
        if (!Directory.Exists(directory))
        {
            throw new ImportException($"Directory not found: {directory}");
        }

        // The pattern leaves out doubles, futures and amateur files.
        var files = Directory.GetFiles(directory, "atp_matches_*.csv")
            .Where(f => MatchFilePattern().IsMatch(Path.GetFileName(f)))
            .Order()
            .ToList();

        return files.Count > 0
            ? files
            : throw new ImportException($"No atp_matches_YYYY.csv or atp_matches_qual_chall_YYYY.csv file found in {directory}");
    }

    private static ImportResult Sum(ImportResult a, ImportResult b) => new(
        Sum(a.Players, b.Players),
        Sum(a.Tournaments, b.Tournaments),
        Sum(a.Matches, b.Matches),
        a.SkippedMatches + b.SkippedMatches);

    private static EntityCounts Sum(EntityCounts a, EntityCounts b) => new(a.Added + b.Added, a.Updated + b.Updated);

    [GeneratedRegex(@"^atp_matches_(qual_chall_)?\d{4}\.csv$")]
    private static partial Regex MatchFilePattern();
}
