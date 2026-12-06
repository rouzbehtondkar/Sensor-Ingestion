using Microsoft.EntityFrameworkCore;
using SensorIngestion.Domain.Entities;

namespace SensorIngestion.Infrastructure.Persistence;

public sealed class SensorIngestionDbContext(
    DbContextOptions<SensorIngestionDbContext> options) : DbContext(options)
{
    public DbSet<SensorReading> SensorReadings => Set<SensorReading>();
    public DbSet<Alert> Alerts => Set<Alert>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<SensorReading>(entity =>
        {
            entity.ToTable("SensorReadings");
            entity.HasKey(reading => new
            {
                reading.DeviceId,
                reading.Metric,
                reading.Timestamp,
                reading.Sequence
            });
            entity.Property(reading => reading.DeviceId).HasMaxLength(200).UseCollation("Latin1_General_100_BIN2");
            entity.Property(reading => reading.Metric).HasMaxLength(50).UseCollation("Latin1_General_100_BIN2");
            entity.HasIndex(reading => new { reading.DeviceId, reading.Metric, reading.Timestamp });
        });

        modelBuilder.Entity<Alert>(entity =>
        {
            entity.ToTable("Alerts");
            entity.HasKey(alert => alert.Id);
            entity.Property(alert => alert.RuleId).HasMaxLength(200).UseCollation("Latin1_General_100_BIN2");
            entity.Property(alert => alert.DeviceId).HasMaxLength(200).UseCollation("Latin1_General_100_BIN2");
            entity.Property(alert => alert.Metric).HasMaxLength(50).UseCollation("Latin1_General_100_BIN2");
            entity.HasIndex(alert => new { alert.RuleId, alert.DeviceId, alert.Metric, alert.EndTimestamp });
        });
    }
}
