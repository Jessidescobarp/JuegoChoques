using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using System.Net;
using System.Net.Http.Json;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Testcontainers.PostgreSql;
using Xunit;

/// <summary>Levanta un PostgreSQL desechable en Docker y la API real encima.</summary>
public sealed class PostgresApiFixture : IAsyncLifetime
{
    readonly PostgreSqlContainer postgres = new PostgreSqlBuilder("postgres:17").Build();
    public WebApplicationFactory<Program> Factory { get; private set; }

    public async Task InitializeAsync()
    {
        await postgres.StartAsync();
        Factory = new WebApplicationFactory<Program>().WithWebHostBuilder(b =>
            b.UseSetting("ConnectionStrings:Scores", postgres.GetConnectionString()));
    }

    public async Task DisposeAsync()
    {
        await Factory.DisposeAsync();
        await postgres.DisposeAsync();
    }
}

public record ScoreDto(string player, string car, int score, int damage);

// Requieren Docker. Para correr solo las pruebas rápidas:
//   dotnet test tests --filter Category!=Integration
[Trait("Category", "Integration")]
public class ScoresApiTests(PostgresApiFixture db) : IClassFixture<PostgresApiFixture>
{
    [Fact]
    public async Task El_ranking_queda_guardado_y_ordenado_por_puntaje()
    {
        var client = db.Factory.CreateClient();
        await client.PostAsJsonAsync("/scores", new ScoreDto("Ana", "Rayo GT", 300, 1000));
        await client.PostAsJsonAsync("/scores", new ScoreDto("Beto", "Colibrí R", 900, 0));
        await client.PostAsJsonAsync("/scores", new ScoreDto("Caro", "Cumbre 4x4", 600, 500));

        // Un cliente nuevo ve lo mismo: los datos viven en la base, no en memoria.
        var ranking = await db.Factory.CreateClient().GetFromJsonAsync<List<ScoreDto>>("/leaderboard");

        var scores = ranking.Select(s => s.score).ToList();
        Assert.Equal(scores.OrderByDescending(s => s), scores);
        Assert.Contains(ranking, s => s == new ScoreDto("Beto", "Colibrí R", 900, 0));
    }

    [Theory]
    [InlineData("", "Rayo GT", 100, 0)]
    [InlineData("Un nombre demasiado largo", "Rayo GT", 100, 0)]
    [InlineData("Ana", "Rayo GT", 2001, 0)]
    [InlineData("Ana", "Rayo GT", 100, -1)]
    public async Task Rechaza_puntajes_no_validos(string player, string car, int score, int damage)
    {
        var response = await db.Factory.CreateClient()
            .PostAsJsonAsync("/scores", new ScoreDto(player, car, score, damage));
        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }
}
