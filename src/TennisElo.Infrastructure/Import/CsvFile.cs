using System.Globalization;
using CsvHelper;

namespace TennisElo.Infrastructure.Import;

internal static class CsvFile
{
    /// <summary>Reads a file row by row. The line number is kept for error messages.</summary>
    public static List<(int Line, T Row)> Read<T>(string path)
    {
        try
        {
            using var reader = new StreamReader(path);
            using var csv = new CsvReader(reader, CultureInfo.InvariantCulture);

            var rows = new List<(int, T)>();
            csv.Read();
            csv.ReadHeader();
            while (csv.Read())
            {
                rows.Add((csv.Parser.RawRow, csv.GetRecord<T>()));
            }

            return rows;
        }
        catch (Exception exception) when (exception is CsvHelperException or IOException)
        {
            throw new ImportException($"Cannot read {Path.GetFileName(path)}: {exception.Message}", exception);
        }
    }
}
