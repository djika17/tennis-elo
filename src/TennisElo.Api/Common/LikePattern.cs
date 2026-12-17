namespace TennisElo.Api.Common;

/// <summary>Builds patterns for the SQL LIKE and ILIKE operators.</summary>
public static class LikePattern
{
    public const string EscapeCharacter = @"\";

    /// <summary>Matches any text containing the value. In the value, % and _ are ordinary characters.</summary>
    public static string Contains(string value)
    {
        var escaped = value.Trim().Replace(@"\", @"\\").Replace("%", @"\%").Replace("_", @"\_");
        return $"%{escaped}%";
    }
}
