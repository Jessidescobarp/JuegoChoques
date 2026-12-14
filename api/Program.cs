using System.Collections.Concurrent;

var builder = WebApplication.CreateBuilder(args);
builder.Services.AddCors(o => o.AddDefaultPolicy(p => p.AllowAnyOrigin().AllowAnyHeader().AllowAnyMethod()));
var app = builder.Build();

// CORS abierto solo en desarrollo, para probar la versión web de Unity.
if (app.Environment.IsDevelopment()) app.UseCors();

// En memoria por ahora; se reemplaza por PostgreSQL.
var scores = new ConcurrentQueue<Score>();

app.MapPost("/scores", (Score score) =>
{
    if (string.IsNullOrWhiteSpace(score.Player) || score.Player.Length > 20 ||
        string.IsNullOrWhiteSpace(score.Car) || score.Car.Length > 30 ||
        score.Value is < 0 or > 2000 || score.Damage < 0)
        return Results.BadRequest("Puntaje no válido.");

    scores.Enqueue(score);
    return Results.Created("/leaderboard", score);
});

app.MapGet("/leaderboard", () => scores.OrderByDescending(s => s.Value).Take(100));

app.Run();

record Score(string Player, string Car, [property: System.Text.Json.Serialization.JsonPropertyName("score")] int Value, int Damage);
