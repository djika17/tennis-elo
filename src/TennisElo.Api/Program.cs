using Microsoft.EntityFrameworkCore;
using TennisElo.Infrastructure.Persistence;

var builder = WebApplication.CreateBuilder(args);

var connectionString = builder.Configuration.GetConnectionString("TennisElo")
    ?? throw new InvalidOperationException("Connection string 'TennisElo' is missing. See the README to configure it.");

builder.Services.AddDbContext<TennisEloDbContext>(options => options.UseNpgsql(connectionString));
builder.Services.AddOpenApi();

var app = builder.Build();

if (app.Environment.IsDevelopment())
{
    app.MapOpenApi();
}

app.UseHttpsRedirection();

app.Run();
