using Compiler.Cli;

namespace Compiler.UnitTests;

public class BaroDriverTest
{
    [Fact]
    public void MissingFile_IsUsageError()
    {
        var path = Path.Combine(Path.GetTempPath(), Guid.NewGuid() + ".trm");
        var output = new StringWriter();
        var error = new StringWriter();

        var exitCode = new BaroDriver(output, error).Run(path);

        Assert.Equal(BaroDriver.UsageError, exitCode);
        Assert.Empty(output.ToString());
        Assert.StartsWith($"Cannot read file at path {path}", error.ToString());
    }

    [Fact]
    public void UsesInjectedFileSystem()
    {
        var path = Path.Combine(Path.GetTempPath(), "Main.trm");
        var fs = new InMemoryFileSystem(new Dictionary<string, string> { [path] = "input a\n{ a }\n" });
        var output = new StringWriter();
        var error = new StringWriter();

        var exitCode = new BaroDriver(output, error, fs).Run(path, new DriverOptions { Emit = EmitKind.Ir });

        Assert.Equal(BaroDriver.Success, exitCode);
        Assert.Equal("input a\n\n{ a: a }\n", output.ToString());
        Assert.Empty(error.ToString());
    }

    [Fact]
    public void WritesResultToOutputFile()
    {
        var path = Path.Combine(Path.GetTempPath(), "Main.trm");
        var outputPath = Path.Combine(Path.GetTempPath(), "Main.xml");
        var fs = new InMemoryFileSystem(new Dictionary<string, string> { [path] = "input a\n{ a }\n" });
        var output = new StringWriter();
        var error = new StringWriter();

        var exitCode = new BaroDriver(output, error, fs)
            .Run(path, new DriverOptions { Emit = EmitKind.Ir, OutputPath = outputPath });

        Assert.Equal(BaroDriver.Success, exitCode);
        Assert.Equal("input a\n\n{ a: a }\n", fs.Written[outputPath]);
        Assert.Empty(output.ToString());
        Assert.Empty(error.ToString());
    }
}
