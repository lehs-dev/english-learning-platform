namespace EStudy.Core.Tests.Shared;

internal static class TestCaseRunner
{
    internal static async Task<int> RunAsync(
        string suite,
        params (string Name, Func<Task> Run)[] cases
    )
    {
        var failed = 0;
        foreach (var (name, run) in cases)
        {
            try
            {
                await run();
                Console.WriteLine($"PASS {name}");
            }
            catch (Exception error)
            {
                failed++;
                Console.Error.WriteLine($"FAIL {name}\n{error}");
            }
        }
        Console.WriteLine(
            $"{suite}: {cases.Length - failed} passed, {failed} failed."
        );
        return failed;
    }
}
