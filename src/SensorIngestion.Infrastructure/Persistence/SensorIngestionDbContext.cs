using Microsoft.EntityFrameworkCore;
using SensorIngestion.Domain.Entities;

namespace SensorIngestion.Infrastructure.Persistence;

// نقطه ارتباط چارچوب نگاشت شیء به داده با پایگاه داده و تعریف نگاشت موجودیت‌ها به جدول‌ها.
public sealed class SensorIngestionDbContext(
    DbContextOptions<SensorIngestionDbContext> options) : DbContext(options)
{
    // مجموعه داده‌های خام حسگر.
    public DbSet<SensorReading> SensorReadings => Set<SensorReading>();
    // مجموعه هشدارهای تولیدشده.
    public DbSet<Alert> Alerts => Set<Alert>();
    // مجموعه نتایج طبقه‌بندی داده‌ها.
    public DbSet<ReadingClassificationRecord> ReadingClassifications => Set<ReadingClassificationRecord>();

    // تنظیم کلیدها، محدودیت ستون‌ها، ارتباط جدول‌ها و شاخص‌های پایگاه داده.
    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<SensorReading>(entity =>
        {
            entity.ToTable("SensorReadings");
            // ترکیب دستگاه، کمیت، زمان و شماره ترتیبی هویت یکتای هر داده است.
            entity.HasKey(reading => new
            {
                reading.DeviceId,
                reading.Metric,
                reading.Timestamp,
                reading.Sequence
            });
            // طول ستون‌ها محدود و مقایسه متن به صورت دقیق و حساس به حروف تنظیم می‌شود.
            entity.Property(reading => reading.DeviceId).HasMaxLength(200).UseCollation("Latin1_General_100_BIN2");
            entity.Property(reading => reading.Metric).HasMaxLength(50).UseCollation("Latin1_General_100_BIN2");
            // این شاخص جست‌وجوی داده بر اساس دستگاه، کمیت و زمان را سریع‌تر می‌کند.
            entity.HasIndex(reading => new { reading.DeviceId, reading.Metric, reading.Timestamp });
        });

        modelBuilder.Entity<ReadingClassificationRecord>(entity =>
        {
            entity.ToTable("ReadingClassifications");
            // کلید طبقه‌بندی با کلید داده اصلی یکسان است.
            entity.HasKey(item => new
            {
                item.DeviceId,
                item.Metric,
                item.Timestamp,
                item.Sequence
            });
            entity.Property(item => item.DeviceId).HasMaxLength(200).UseCollation("Latin1_General_100_BIN2");
            entity.Property(item => item.Metric).HasMaxLength(50).UseCollation("Latin1_General_100_BIN2");
            // هر نتیجه طبقه‌بندی به یک داده حسگر وابسته است؛ با حذف داده اصلی، نتیجه آن هم حذف می‌شود.
            entity.HasOne<SensorReading>()
                .WithMany()
                .HasForeignKey(item => new
                {
                    item.DeviceId,
                    item.Metric,
                    item.Timestamp,
                    item.Sequence
                })
                .OnDelete(DeleteBehavior.Cascade);
            // این شاخص فیلتر داده‌ها بر اساس دستگاه، کمیت، زمان و نوع طبقه‌بندی را بهبود می‌دهد.
            entity.HasIndex(item => new
            {
                item.DeviceId,
                item.Metric,
                item.Timestamp,
                item.Classification
            });
        });

        modelBuilder.Entity<Alert>(entity =>
        {
            entity.ToTable("Alerts");
            // شناسه هشدار کلید اصلی جدول است.
            entity.HasKey(alert => alert.Id);
            entity.Property(alert => alert.RuleId).HasMaxLength(200).UseCollation("Latin1_General_100_BIN2");
            entity.Property(alert => alert.DeviceId).HasMaxLength(200).UseCollation("Latin1_General_100_BIN2");
            entity.Property(alert => alert.Metric).HasMaxLength(50).UseCollation("Latin1_General_100_BIN2");
            // برای یافتن آخرین هشدار یک قانون روی دستگاه و کمیت مشخص شاخص می‌سازیم.
            entity.HasIndex(alert => new { alert.RuleId, alert.DeviceId, alert.Metric, alert.EndTimestamp });
        });
    }
}
