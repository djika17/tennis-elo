using System.Diagnostics;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using TennisElo.Importer;
using TennisElo.Infrastructure.Elo;
using TennisElo.Infrastructure.Import;
using TennisElo.Infrastructure.Persistence;

if (args.Length != 1)
{
    Console.Error.WriteLine("Usage: TennisElo.Importer <directory containing the ATP CSV files>");
    Console.Error.WriteLine("       TennisElo.Importer calibrate");
    return 1;
}

var configuration = new ConfigurationBuilder()
    .AddUserSecrets<Program>()
    .AddEnvironmentVariables()
    .Build();

var connectionString = configuration.GetConnectionString("TennisElo");
if (connectionString is null)
{
    Console.Error.WriteLine("Connection string 'TennisElo' is missing. See the README to configure it.");
    return 1;
}

var options = new DbContextOptionsBuilder<TennisEloDbContext>().UseNpgsql(connectionString).Options;
await using var context = new TennisEloDbContext(options);

if (args[0] == "calibrate")
{
    await CalibrationReport.PrintAsync(context);
    return 0;
}

try
{
    var stopwatch = Stopwatch.StartNew();
    var result = await new AtpImporter(context).ImportAsync(args[0], Console.WriteLine);

    Console.WriteLine();
    Console.WriteLine($"Players:     {result.Players.Added} added, {result.Players.Updated} updated");
    Console.WriteLine($"Tournaments: {result.Tournaments.Added} added, {result.Tournaments.Updated} updated");
    Console.WriteLine($"Matches:     {result.Matches.Added} added, {result.Matches.Updated} updated, {result.SkippedMatches} skipped (unknown player, or same player twice)");
    Console.WriteLine($"Duration:    {stopwatch.Elapsed.TotalSeconds:F0} s");

    stopwatch.Restart();
    var ratedPlayers = await new EloRatingUpdater(context).UpdateAsync();
    Console.WriteLine($"Elo ratings: {ratedPlayers} players, computed in {stopwatch.Elapsed.TotalSeconds:F0} s");
    return 0;
}
catch (ImportException exception)
{
    Console.Error.WriteLine($"Import failed. {exception.Message}");
    return 1;
}
