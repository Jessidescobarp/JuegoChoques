using System.Text.Json.Serialization;
using JuegoChoques.Api.Data;
using Microsoft.EntityFrameworkCore;

var builder = WebApplication.CreateBuilder(args);
builder.Services.AddCors(o => o.AddDefaultPolicy(p => p.AllowAnyOrigin().AllowAnyHeader().AllowAnyMethod()));
builder.Services.AddDbContext<ScoresDb>(o =>
    o.UseNpgsql(builder.Configuration.GetConnectionString("Scores")
        ?? throw new InvalidOperationException("Falta ConnectionStrings:Scores.")));
var app = builder.Build();

// CORS abierto solo en desarrollo, para probar la versión web de Unity.
if (app.Environment.IsDevelopment()) app.UseCors();

// Crea o actualiza las tablas al arrancar.
using (var scope = app.Services.CreateScope())
    scope.ServiceProvider.GetRequiredService<ScoresDb>().Database.Migrate();

app.MapPost("/scores", async (Score score, ScoresDb db) =>
{
    if (string.IsNullOrWhiteSpace(score.Player) || score.Player.Length > 20 ||
        string.IsNullOrWhiteSpace(score.Car) || score.Car.Length > 30 ||
        score.Value is < 0 or > 2000 || score.Damage < 0)
        return Results.BadRequest("Puntaje no válido.");

    db.Scores.Add(new ScoreEntry
    {
        Player = score.Player,
        Car = score.Car,
        Value = score.Value,
        Damage = score.Damage,
        CreatedAt = DateTimeOffset.UtcNow,
    });
    await db.SaveChangesAsync();
    return Results.Created("/leaderboard", score);
});

app.MapGet("/leaderboard", (ScoresDb db) => db.Scores
    .OrderByDescending(s => s.Value).ThenBy(s => s.Id)
    .Take(100)
    .Select(s => new Score(s.Player, s.Car, s.Value, s.Damage))
    .ToListAsync());

app.Run();

record Score(string Player, string Car, [property: JsonPropertyName("score")] int Value, int Damage);

public partial class Program;
