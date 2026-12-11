namespace SensorIngestion.Domain.Enums;

// وضعیت نهایی قابل قبول بودن یک قرائت پس از بررسی قوانین را مشخص می‌کند.
public enum ReadingClassification
{
    // قرائت هیچ قانون فعالی را نقض نکرده است.
    Acceptable = 1,
    // قرائت حداقل یکی از قوانین فعال را نقض کرده است.
    Unacceptable = 2
}
