using CsvHelper.Configuration.Attributes;

namespace TennisElo.Infrastructure.Import;

/// <summary>Columns used from atp_players.csv.</summary>
internal class PlayerRow
{
    [Name("player_id")]
    public int Id { get; init; }

    [Name("name_first")]
    public string FirstName { get; init; } = "";

    [Name("name_last")]
    public string LastName { get; init; } = "";

    [Name("hand")]
    public string Hand { get; init; } = "";

    [Name("dob")]
    public string BirthDate { get; init; } = "";

    [Name("ioc")]
    public string CountryCode { get; init; } = "";

    [Name("height")]
    public int? Height { get; init; }
}
