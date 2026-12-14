using Microsoft.EntityFrameworkCore;

namespace JuegoChoques.Api.Data;

/// <summary>Un puntaje guardado al terminar una partida.</summary>
public class ScoreEntry
{
    public long Id { get; set; }
    public required string Player { get; set; }
    public required string Car { get; set; }
    public int Value { get; set; }
    public int Damage { get; set; }
    public DateTimeOffset CreatedAt { get; set; }
}

public class ScoresDb(DbContextOptions<ScoresDb> options) : DbContext(options)
{
    public DbSet<ScoreEntry> Scores => Set<ScoreEntry>();

    protected override void OnModelCreating(ModelBuilder model)
    {
        var score = model.Entity<ScoreEntry>();
        score.ToTable("scores");
        score.Property(s => s.Id).HasColumnName("id");
        score.Property(s => s.Player).HasColumnName("player").HasMaxLength(20);
        score.Property(s => s.Car).HasColumnName("car").HasMaxLength(30);
        score.Property(s => s.Value).HasColumnName("score");
        score.Property(s => s.Damage).HasColumnName("damage");
        score.Property(s => s.CreatedAt).HasColumnName("created_at");
        // El ranking ordena por puntaje: índice para no recorrer toda la tabla.
        score.HasIndex(s => s.Value).IsDescending().HasDatabaseName("ix_scores_score");
    }
}
