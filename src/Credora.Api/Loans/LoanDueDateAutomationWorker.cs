namespace Credora.Api.Loans;

public sealed class LoanDueDateAutomationWorker(
    IServiceScopeFactory scopeFactory,
    ILogger<LoanDueDateAutomationWorker> logger) : BackgroundService
{
    private static readonly TimeSpan IdleDelay = TimeSpan.FromMinutes(15);

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        while (!stoppingToken.IsCancellationRequested)
        {
            try
            {
                await using var scope = scopeFactory.CreateAsyncScope();
                var automation = scope.ServiceProvider
                    .GetRequiredService<LoanDueDateAutomationService>();
                var processed = await automation.ProcessAsync(stoppingToken);
                if (processed > 0)
                {
                    logger.LogInformation(
                        "Automatic loan due-date processing posted {ProcessedCount} journal and subledger entries.",
                        processed);
                }
            }
            catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
            {
                break;
            }
            catch (Exception exception)
            {
                logger.LogError(
                    "Automatic loan due-date processing failed with error type {ErrorType}.",
                    exception.GetType().Name);
            }

            try
            {
                await Task.Delay(IdleDelay, stoppingToken);
            }
            catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
            {
                break;
            }
        }
    }
}
