using EStudy.Application.Common;

namespace EStudy.Core.Tests.Shared;

internal static class TestAssert
{
    internal static void Equal<T>(T expected, T actual)
    {
        if (!EqualityComparer<T>.Default.Equals(expected, actual))
            throw new InvalidOperationException(
                $"Expected {expected}, got {actual}."
            );
    }

    internal static async Task UseCaseErrorAsync(
        int status,
        string code,
        Func<Task> action
    )
    {
        try
        {
            await action();
        }
        catch (UseCaseException error)
        {
            Equal(status, error.Status);
            Equal(code, error.Code);
            return;
        }
        throw new InvalidOperationException($"Expected use-case error {code}.");
    }

    internal static void UseCaseError(int status, string code, Action action)
    {
        try
        {
            action();
        }
        catch (UseCaseException error)
        {
            Equal(status, error.Status);
            Equal(code, error.Code);
            return;
        }
        throw new InvalidOperationException($"Expected use-case error {code}.");
    }

    internal static async Task ThrowsAsync<TException>(Func<Task> action)
        where TException : Exception
    {
        try
        {
            await action();
        }
        catch (TException)
        {
            return;
        }
        throw new InvalidOperationException(
            $"Expected {typeof(TException).Name}."
        );
    }

    internal static Task Sync(Action action)
    {
        action();
        return Task.CompletedTask;
    }
}
