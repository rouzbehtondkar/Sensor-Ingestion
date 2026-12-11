using SensorIngestion.Domain.Entities;

namespace SensorIngestion.Application.Rules;

// قرارداد مشترک تمام عملگرهای ارزیابی قانون.
public interface IRuleOperator
{
    // نام یکتای عملگر که با مقدار ثبت‌شده در قانون تطبیق داده می‌شود.
    string Name { get; }
    // قانون را روی داده‌ها اجرا می‌کند و نتیجه بررسی را برمی‌گرداند.
    IReadOnlyList<RuleEvaluation> Evaluate(
        Rule rule,
        IReadOnlyList<SensorReading> readings);
}
