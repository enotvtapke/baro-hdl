using Compiler.Cli;

namespace Compiler.UnitTests;

public class BaroDriverTest
{
    [Fact]
    public void MissingFile_IsUsageError()
    {
        var path = Path.Combine(Path.GetTempPath(), Guid.NewGuid() + ".baro");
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
        var path = Path.Combine(Path.GetTempPath(), "Main.baro");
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
        var path = Path.Combine(Path.GetTempPath(), "Main.baro");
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

    [Fact]
    public void ImportsPackageFromSourceRoots()
    {
        var path = Path.Combine(Path.GetTempPath(), "Main.baro");
        var sourceRoot = Path.Combine(Path.GetTempPath(), "packages");
        var fs = new InMemoryFileSystem(new Dictionary<string, string>
        {
            [path] = "import \"geometry/vector.baro\"\ninput a\n{ out: Double(a) }\n",
            [Path.Combine(sourceRoot, "geometry", "vector.baro")] = "pub macro Double(x) = x + x\n"
        });
        var output = new StringWriter();
        var error = new StringWriter();

        var exitCode = new BaroDriver(output, error, fs)
            .Run(path, new DriverOptions { Emit = EmitKind.Netlist, SourceRoots = [sourceRoot] });

        Assert.Equal(BaroDriver.Success, exitCode);
        Assert.Contains("Adder#0", output.ToString());
        Assert.Empty(error.ToString());
    }

    [Fact]
    public void FileInsidePackageFromSourceRoots_IsModuleOfThatPackage()
    {
        var sourceRoot = Path.Combine(Path.GetTempPath(), "packages");
        var path = Path.Combine(sourceRoot, "geometry", "demos", "Main.baro");
        var fs = new InMemoryFileSystem(new Dictionary<string, string>
        {
            [path] = "import \"/vector.baro\"\ninput a\n{ out: Double(a), unknown: Missing(a) }\n",
            [Path.Combine(sourceRoot, "geometry", "vector.baro")] = "pub macro Double(x) = x + x\n"
        });
        var output = new StringWriter();
        var error = new StringWriter();

        var exitCode = new BaroDriver(output, error, fs).Run(path, new DriverOptions { SourceRoots = [sourceRoot] });

        Assert.Equal(BaroDriver.CompilationFailed, exitCode);
        Assert.StartsWith("Error: Unresolved reference 'Missing'\nAt geometry/demos/Main.baro:3:", error.ToString());
    }

    [Fact]
    public void MissingSourceRoot_IsUsageError()
    {
        var path = Path.Combine(Path.GetTempPath(), "Main.baro");
        var sourceRoot = Path.Combine(Path.GetTempPath(), "no-packages-here");
        var fs = new InMemoryFileSystem(new Dictionary<string, string> { [path] = "input a\n{ a }\n" });
        var output = new StringWriter();
        var error = new StringWriter();

        var exitCode = new BaroDriver(output, error, fs).Run(path, new DriverOptions { SourceRoots = [sourceRoot] });

        Assert.Equal(BaroDriver.UsageError, exitCode);
        Assert.Empty(output.ToString());
        Assert.Equal($"Source root {sourceRoot} is not a folder\n", error.ToString());
    }
}
