namespace EStudy.Application.Common;

// Invoke only for commands with persisted receipts. Each invocation owns a new transaction.
internal static class ReceiptRetry
{
    internal static async Task<T> RunAsync<T>(
        IPlatformSession session,
        Func<Task<T>> command,
        CancellationToken ct
    )
    {
        for (var attempt = 0; ; attempt++)
        {
            try
            {
                return await command();
            }
            catch (Exception error) when (session.IsDeadlock(error))
            {
                if (attempt >= 2)
                    throw new UseCaseException(
                        409,
                        "platform.deadlock",
                        "Concurrent operation. Retry with the same request ID."
                    );
                await Task.Delay(
                    TimeSpan.FromMilliseconds(25 * (attempt + 1)),
                    ct
                );
            }
        }
    }
}
