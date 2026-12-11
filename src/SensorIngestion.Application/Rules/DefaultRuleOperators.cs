namespace SensorIngestion.Application.Rules;

// فهرست عملگرهایی که به‌صورت پیش‌فرض در موتور قانون ثبت می‌شوند.
public static class DefaultRuleOperators
{
    public static IReadOnlyList<IRuleOperator> Create() =>
    [
        new GreaterThanRuleOperator(), // بزرگ‌تر از حد
        new GreaterThanOrEqualRuleOperator(), // بزرگ‌تر یا مساوی حد
        new LessThanRuleOperator(), // کوچک‌تر از حد
        new LessThanOrEqualRuleOperator(), // کوچک‌تر یا مساوی حد
        new EqualRuleOperator(), // برابر با حد
        new BetweenRuleOperator(), // خارج از بازه مجاز
        new SustainedAboveRuleOperator() // بالاتر ماندن از حد برای مدت مشخص
    ];
}
