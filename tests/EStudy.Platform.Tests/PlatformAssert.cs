using EStudy.Application.Common;
using EStudy.Domain.Common;

internal static class PlatformAssert
{
    internal static void Check(bool ok, string label)
    {
        if (!ok)
            throw new InvalidOperationException("FAIL " + label);
        Console.WriteLine("PASS " + label);
    }

    internal static async Task Denied(Func<Task> command, string code)
    {
        try
        {
            await command();
        }
        catch (UseCaseException error) when (error.Code == code)
        {
            Console.WriteLine("PASS refused " + code);
            return;
        }
        catch (DomainException error) when (error.Code == code)
        {
            Console.WriteLine("PASS refused " + code);
            return;
        }
        throw new InvalidOperationException("Expected rejection " + code);
    }
}
