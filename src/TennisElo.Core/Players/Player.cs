namespace TennisElo.Core.Players;

public class Player
{
    /// <summary>Player id from Jeff Sackmann's dataset. Names are not unique, so never match players by name.</summary>
    public required int Id { get; init; }

    public string? FirstName { get; set; }

    public string? LastName { get; set; }

    /// <summary>Null when the source does not know the playing hand.</summary>
    public Hand? Hand { get; set; }

    /// <summary>Null when the date is missing or incomplete in the source.</summary>
    public DateOnly? BirthDate { get; set; }

    /// <summary>Three-letter IOC country code.</summary>
    public string? CountryCode { get; set; }

    public int? HeightCm { get; set; }
}
