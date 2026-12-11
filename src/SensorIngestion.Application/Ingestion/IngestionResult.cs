using SensorIngestion.Domain.Entities;

namespace SensorIngestion.Application.Ingestion;

// خروجی کامل سرویس ورود اطلاعات را در قالب یک شیء واحد برمی‌گرداند.
public sealed record IngestionResult(
    // فهرست قرائت‌های معتبر و یکتایی که از فایل استخراج شده‌اند.
    IReadOnlyList<SensorReading> Readings,
    // گزارش آماری شامل تعداد خط‌ها، تکراری‌ها و خطاها.
    IngestionReport Report);
