using Microsoft.EntityFrameworkCore;

namespace TruancySimulator.History;

public sealed class HistoryDbContext(DbContextOptions<HistoryDbContext> options) : DbContext(options)
{
    public DbSet<HistoryEntry> Records => Set<HistoryEntry>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<HistoryEntry>(entry =>
        {
            entry.ToTable("history_records");
            entry.HasKey(record => new { record.SessionId, record.Day, record.Subject });
            entry.Property(record => record.Subject).HasConversion<int>();
        });
    }
}

public sealed class HistoryEntry
{
    public Guid SessionId { get; set; }
    public int Day { get; set; }
    public Subject Subject { get; set; }
    public bool Asked { get; set; }
}
