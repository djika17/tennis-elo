using CsvHelper.Configuration.Attributes;

namespace TennisElo.Infrastructure.Import;

/// <summary>Columns used from atp_matches_YYYY.csv. Serve statistics are left out on purpose.</summary>
internal class MatchRow
{
    [Name("tourney_id")]
    public string TournamentId { get; init; } = "";

    [Name("tourney_name")]
    public string TournamentName { get; init; } = "";

    [Name("surface")]
    public string Surface { get; init; } = "";

    [Name("draw_size")]
    public int? DrawSize { get; init; }

    [Name("tourney_level")]
    public string Level { get; init; } = "";

    [Name("tourney_date")]
    public string StartDate { get; init; } = "";

    [Name("match_num")]
    public int MatchNumber { get; init; }

    [Name("winner_id")]
    public int WinnerId { get; init; }

    [Name("loser_id")]
    public int LoserId { get; init; }

    [Name("score")]
    public string Score { get; init; } = "";

    [Name("best_of")]
    public int BestOf { get; init; }

    [Name("round")]
    public string Round { get; init; } = "";

    [Name("minutes")]
    public int? Minutes { get; init; }

    [Name("winner_rank")]
    public int? WinnerRank { get; init; }

    [Name("loser_rank")]
    public int? LoserRank { get; init; }
}
