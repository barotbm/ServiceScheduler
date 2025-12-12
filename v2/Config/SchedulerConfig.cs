namespace v2.Config;

/// <summary>
/// Configuration settings for the scheduler.
/// Allows customization of serving ratios and fairness constraints.
/// </summary>
public class SchedulerConfig
{
    /// <summary>
    /// Weight for VIP customers in the serving ratio.
    /// Default: 2 (meaning 2 VIPs for every 1 Regular in a perfect ratio).
    /// </summary>
    public int VipWeight { get; set; } = 2;

    /// <summary>
    /// Weight for Regular customers in the serving ratio.
    /// Default: 1
    /// </summary>
    public int RegularWeight { get; set; } = 1;

    /// <summary>
    /// Maximum time a Regular customer should wait before being prioritized
    /// regardless of the VIP:Regular ratio.
    /// This ensures fairness and prevents starvation.
    /// Default: 5 minutes
    /// </summary>
    public TimeSpan MaxRegularWait { get; set; } = TimeSpan.FromMinutes(5);

    /// <summary>
    /// Validates the configuration settings.
    /// </summary>
    public void Validate()
    {
        if (VipWeight < 1)
            throw new InvalidOperationException("VipWeight must be at least 1");

        if (RegularWeight < 1)
            throw new InvalidOperationException("RegularWeight must be at least 1");

        if (MaxRegularWait <= TimeSpan.Zero)
            throw new InvalidOperationException("MaxRegularWait must be positive");
    }

    /// <summary>
    /// Gets the configured ratio as a string (e.g., "2:1").
    /// </summary>
    public string GetRatioDescription() => $"{VipWeight}:{RegularWeight}";

    /// <summary>
    /// Creates a default configuration.
    /// </summary>
    public static SchedulerConfig Default() => new SchedulerConfig();

    public override string ToString() =>
        $"VIP:Regular = {VipWeight}:{RegularWeight}, MaxWait = {MaxRegularWait.TotalMinutes:F1}min";
}
