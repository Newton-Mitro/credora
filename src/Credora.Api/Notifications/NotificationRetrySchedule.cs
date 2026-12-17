namespace Credora.Api.Notifications;

public static class NotificationRetrySchedule
{
    public const int MaximumAttempts = 5;

    public static TimeSpan? DelayAfterFailure(int attemptNumber) => attemptNumber switch
    {
        1 => TimeSpan.FromMinutes(1),
        2 => TimeSpan.FromMinutes(5),
        3 => TimeSpan.FromMinutes(15),
        4 => TimeSpan.FromHours(1),
        _ => null
    };
}
