using Compiler.Cli;

namespace Compiler.UnitTests;

public class BaroCliTest
{
    [Theory]
    [InlineData("--recursion-limit", "0")]
    [InlineData("--recursion-limit", "-1")]
    [InlineData("--recursion-limit", "many")]
    [InlineData("--expansion-limit", "0")]
    [InlineData("--expansion-limit", "many")]
    public void InvalidLimit_IsUsageError(string option, string limit)
    {
        var output = new StringWriter();
        var error = new StringWriter();

        var exitCode = BaroCli.Run(["Main.baro", $"{option}={limit}"], output, error);

        Assert.Equal(BaroDriver.UsageError, exitCode);
        Assert.Empty(output.ToString());
        Assert.StartsWith($"{option} must be a positive integer, got '{limit}'", error.ToString());
    }
}
