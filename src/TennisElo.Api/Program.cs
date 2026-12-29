using System.Text.Json.Serialization;
using Microsoft.EntityFrameworkCore;
using Serilog;
using Serilog.Formatting.Compact;
using TennisElo.Api.EloRanking;
using TennisElo.Api.HeadToHead;
using TennisElo.Api.Hosting;
using TennisElo.Api.Matches;
using TennisElo.Api.PlayerElo;
using TennisElo.Api.Players;
using TennisElo.Api.PlayerStats;
using TennisElo.Api.Tournaments;
using TennisElo.Api.WinProbability;
using TennisElo.Infrastructure.Persistence;

var builder = WebApplication.CreateBuilder(args);

var connectionString = builder.Configuration.GetConnectionString("TennisElo")
    ?? throw new InvalidOperationException("Connection string 'TennisElo' is missing. See the README to configure it.");

builder.Services.AddSerilog(logger =>
{
    logger.ReadFrom.Configuration(builder.Configuration);

    // Readable text on a developer's screen, one JSON object per line everywhere else, for tools to search.
    if (builder.Environment.IsDevelopment())
    {
        logger.WriteTo.Console();
    }
    else
    {
        logger.WriteTo.Console(new RenderedCompactJsonFormatter());
    }
});

builder.Services.AddDbContext<TennisEloDbContext>(options => options.UseNpgsql(connectionString));
builder.Services.AddScoped<PlayerService>();
builder.Services.AddScoped<TournamentService>();
builder.Services.AddScoped<MatchService>();
builder.Services.AddScoped<HeadToHeadService>();
builder.Services.AddScoped<PlayerStatsService>();
builder.Services.AddScoped<PlayerEloService>();
builder.Services.AddScoped<WinProbabilityService>();
builder.Services.AddScoped<EloRankingService>();

builder.Services.AddHostedService<DatabaseWarmup>();
// No database check: the host calls /health all the time, which would keep the online database awake.
builder.Services.AddHealthChecks();

builder.Services.AddOpenApi(options => options.AddDocumentTransformer((document, _, _) =>
{
    document.Info.Title = "TennisElo";
    document.Info.Description =
        "ATP singles statistics and Elo ratings, from 1968 to June 2026: the data is not live. " +
        "Match data by [Jeff Sackmann / Tennis Abstract](https://github.com/JeffSackmann), licensed under " +
        "[CC BY-NC-SA 4.0](https://creativecommons.org/licenses/by-nc-sa/4.0/). " +
        "Elo method inspired by [Tennis Abstract](https://www.tennisabstract.com/).";
    return Task.CompletedTask;
}));
builder.Services.AddValidation();
builder.Services.AddProblemDetails();
builder.Services.ConfigureHttpJsonOptions(options =>
    options.SerializerOptions.Converters.Add(new JsonStringEnumConverter()));

// Same behaviour in every environment: a malformed parameter is a 400, not an exception.
builder.Services.Configure<RouteHandlerOptions>(options => options.ThrowOnBadRequest = false);

var app = builder.Build();

// One line per request, with its status and duration. First, to see the final status of failed requests.
app.UseSerilogRequestLogging(options => options.GetLevel = RequestLogLevel.Get);

// Both return ProblemDetails: the first for unhandled exceptions, the second for empty error responses.
app.UseExceptionHandler();
app.UseStatusCodePages();

app.UseHttpsRedirection();

// In every environment: the API is public and read-only, so its description is too.
app.MapOpenApi();
app.UseSwaggerUI(options => options.SwaggerEndpoint("/openapi/v1.json", "TennisElo"));

app.MapHealthChecks("/health");
app.MapGet("/", () => TypedResults.Redirect("/swagger")).ExcludeFromDescription();

app.MapPlayerEndpoints();
app.MapTournamentEndpoints();
app.MapMatchEndpoints();
app.MapHeadToHeadEndpoints();
app.MapPlayerStatsEndpoints();
app.MapPlayerEloEndpoints();
app.MapWinProbabilityEndpoints();
app.MapEloRankingEndpoints();

app.Run();
