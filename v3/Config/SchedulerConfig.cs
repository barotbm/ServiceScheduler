namespace v3.Config;

/// <summary>
/// Configuration settings for the scheduler.
/// Can be loaded from appsettings.json or environment variables.
/// </summary>
public class SchedulerConfig
{
    public int VipWeight { get; set; } = 2;
    public int RegularWeight { get; set; } = 1;
    public double MaxRegularWaitMinutes { get; set; } = 5.0;

    public TimeSpan MaxRegularWait => TimeSpan.FromMinutes(MaxRegularWaitMinutes);

    public void Validate()
    {
        if (VipWeight < 1)
            throw new InvalidOperationException("VipWeight must be at least 1");

        if (RegularWeight < 1)
            throw new InvalidOperationException("RegularWeight must be at least 1");

        if (MaxRegularWaitMinutes <= 0)
            throw new InvalidOperationException("MaxRegularWaitMinutes must be positive");
    }

    public string GetRatioDescription() => $"{VipWeight}:{RegularWeight}";

    public override string ToString() =>
        $"VIP:Regular = {VipWeight}:{RegularWeight}, MaxWait = {MaxRegularWaitMinutes:F1}min";
}

/// <summary>
/// Redis connection configuration.
/// </summary>
public class RedisConfig
{
    public string ConnectionString { get; set; } = "localhost:6379";
    public bool EnableFallback { get; set; } = true;

    public void Validate()
    {
        if (string.IsNullOrWhiteSpace(ConnectionString))
            throw new InvalidOperationException("Redis ConnectionString cannot be empty");
    }
}
