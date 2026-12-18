using Compiler.Cli;

namespace Compiler.UnitTests;

public class BaroCliTest
{
    [Theory]
    [InlineData("0")]
    [InlineData("-1")]
    [InlineData("many")]
    public void InvalidRecursionLimit_IsUsageError(string limit)
    {
        var output = new StringWriter();
        var error = new StringWriter();

        var exitCode = BaroCli.Run(["Main.trm", $"--recursion-limit={limit}"], output, error);

        Assert.Equal(BaroDriver.UsageError, exitCode);
        Assert.Empty(output.ToString());
        Assert.StartsWith($"--recursion-limit must be a positive integer, got '{limit}'", error.ToString());
    }
}
