using System.Text.Json.Serialization;
using Microsoft.EntityFrameworkCore;
using TennisElo.Api.EloRanking;
using TennisElo.Api.HeadToHead;
using TennisElo.Api.Matches;
using TennisElo.Api.Players;
using TennisElo.Api.PlayerStats;
using TennisElo.Api.Tournaments;
using TennisElo.Infrastructure.Persistence;

var builder = WebApplication.CreateBuilder(args);

var connectionString = builder.Configuration.GetConnectionString("TennisElo")
    ?? throw new InvalidOperationException("Connection string 'TennisElo' is missing. See the README to configure it.");

builder.Services.AddDbContext<TennisEloDbContext>(options => options.UseNpgsql(connectionString));
builder.Services.AddScoped<PlayerService>();
builder.Services.AddScoped<TournamentService>();
builder.Services.AddScoped<MatchService>();
builder.Services.AddScoped<HeadToHeadService>();
builder.Services.AddScoped<PlayerStatsService>();
builder.Services.AddScoped<EloRankingService>();

builder.Services.AddOpenApi();
builder.Services.AddValidation();
builder.Services.AddProblemDetails();
builder.Services.ConfigureHttpJsonOptions(options =>
    options.SerializerOptions.Converters.Add(new JsonStringEnumConverter()));

// Same behaviour in every environment: a malformed parameter is a 400, not an exception.
builder.Services.Configure<RouteHandlerOptions>(options => options.ThrowOnBadRequest = false);

var app = builder.Build();

// Both return ProblemDetails: the first for unhandled exceptions, the second for empty error responses.
app.UseExceptionHandler();
app.UseStatusCodePages();

app.UseHttpsRedirection();

// In every environment: the API is public and read-only, so its description is too.
app.MapOpenApi();

app.MapPlayerEndpoints();
app.MapTournamentEndpoints();
app.MapMatchEndpoints();
app.MapHeadToHeadEndpoints();
app.MapPlayerStatsEndpoints();
app.MapEloRankingEndpoints();

app.Run();
