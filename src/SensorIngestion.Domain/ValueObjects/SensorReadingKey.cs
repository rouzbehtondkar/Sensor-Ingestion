namespace SensorIngestion.Domain.ValueObjects;

// این نوع فقط هویت یک قرائت را نگهداری می‌کند، نه تمام اطلاعات اندازه‌گیری آن را.
// چون ValueObject است، دو نمونه با مقادیر یکسان برابر در نظر گرفته می‌شوند.
public readonly record struct SensorReadingKey(
    // شناسه دستگاه؛ بخشی از هویت قرائت.
    string DeviceId,
    // نوع شاخص؛ بخشی از هویت قرائت.
    string Metric,
    // زمان ثبت؛ بخشی از هویت قرائت.
    DateTimeOffset Timestamp,
    // شماره توالی؛ قرائت‌های هم‌زمان را از هم متمایز می‌کند.
    int Sequence);
