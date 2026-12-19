using Compiler.Diagnostics;
using Compiler.Pipeline;
using Compiler.Source;

namespace Compiler.UnitTests;

public class CompilationTest
{
    [Fact]
    public void ValidProgram_BecomesPlacedCircuit()
    {
        var compilation = Compilation.OfText("input a\ninput b\n{ sum: a + b }\n");

        Assert.Empty(compilation.Diagnostics.Items);
        var circuit = Assert.IsType<Target.Circuit>(compilation.Circuit);
        var adder = Assert.Single(circuit.Netlist.Components);
        Assert.Contains(adder, circuit.Layout.Components.Keys);
        Assert.Equal(["a", "b"], circuit.Netlist.Inputs.Select(input => input.Name));
        Assert.Equal(["sum"], circuit.Netlist.Outputs.Select(output => output.Name));
    }

    [Fact]
    public void InvalidProgram_HasDiagnosticsAtInMemoryFile()
    {
        var compilation = Compilation.OfText("{ out: missing }\n");

        Assert.Null(compilation.Circuit);
        Assert.Contains("At program/main.trm:1:", DiagnosticRenderer.RenderAll(compilation.Diagnostics));
    }

    [Fact]
    public void ImportFromOwnPackage_IsRejectedBecauseTextIsTheOnlyModule()
    {
        var compilation = Compilation.OfText("import \"/lib.trm\"\ninput a\n{ a }\n");

        Assert.Null(compilation.Circuit);
        var error = Assert.Single(compilation.Diagnostics.Errors);
        Assert.Equal("Cannot resolve import '/lib.trm': package 'program' has no modules to import", error.Message);
    }

    [Fact]
    public void ImportOfPackage_ReadsModuleFromSourceRoot()
    {
        var sourceRoot = Directory.CreateTempSubdirectory("baro-packages");
        try
        {
            Directory.CreateDirectory(Path.Combine(sourceRoot.FullName, "geometry"));
            File.WriteAllText(Path.Combine(sourceRoot.FullName, "geometry", "vector.trm"), "pub macro Double(x) = x + x\n");

            var compilation = Compilation.OfText(
                "import \"geometry/vector.trm\"\ninput a\n{ out: Double(a) }\n",
                new CompilationOptions { SourceRoots = [new AbsolutePath(sourceRoot.FullName)] }
            );

            Assert.Empty(compilation.Diagnostics.Items);
            Assert.Single(compilation.Circuit!.Netlist.Components);
        }
        finally
        {
            sourceRoot.Delete(recursive: true);
        }
    }

    [Fact]
    public void ImportOfPackage_FailsWithoutSourceRoots()
    {
        var compilation = Compilation.OfText("import \"geometry/vector.trm\"\ninput a\n{ a }\n");

        Assert.Null(compilation.Circuit);
        var error = Assert.Single(compilation.Diagnostics.Errors);
        Assert.Equal("Cannot resolve import 'geometry/vector.trm': package 'geometry' is not found", error.Message);
    }

    [Fact]
    public void CircuitBeyondBoxLimits_IsRejected()
    {
        var inputs = string.Concat(Enumerable.Range(0, 11).Select(index => $"input i{index}\n"));

        var compilation = Compilation.OfText($"{inputs}{{ out: i0 }}\n");

        Assert.Null(compilation.Circuit);
        Assert.Contains(compilation.Diagnostics.Errors, error => error.Message.Contains("input pins"));
    }

    [Fact]
    public void ExpansionLimit_StopsCompilation()
    {
        const string program = "macro inc(x) { x + 1 }\ninput a\n{ out: inc(inc(inc(a))) }\n";

        var compilation = Compilation.OfText(
            program, new CompilationOptions { Limits = new CompilerLimits { ExpansionLimit = 2 } }
        );

        Assert.Null(compilation.Circuit);
        Assert.Contains(compilation.Diagnostics.Errors, error => error.Message.StartsWith("Expansion limit of 2"));
    }

    [Fact]
    public void NetlistGoal_DoesNotPlaceCircuitOrCheckItsLimits()
    {
        var inputs = string.Concat(Enumerable.Range(0, 11).Select(index => $"input i{index}\n"));

        var compilation = Compilation.OfText(
            $"{inputs}{{ out: i0 }}\n", new CompilationOptions { Goal = CompilationGoal.Netlist }
        );

        Assert.Empty(compilation.Diagnostics.Items);
        Assert.Equal(11, compilation.Netlist!.Inputs.Count);
        Assert.Null(compilation.Circuit);
    }

    [Fact]
    public void StopAfter_LeavesProgramAsOfThatStage()
    {
        var compilation = Compilation.OfText(
            "macro inc(x) { x + 1 }\ninput a\n{ out: inc(a) }\n", new CompilationOptions { StopAfter = Stage.Parse }
        );

        Assert.Empty(compilation.Diagnostics.Items);
        Assert.Single(compilation.Program.EntryModule.GlobalDefinitions);
        Assert.Null(compilation.Netlist);
        Assert.Null(compilation.Circuit);
    }

    [Fact]
    public void OfFile_FailsWhenFileCannotBeRead()
    {
        var file = new AbsolutePath(Path.Combine(Path.GetTempPath(), "Missing.trm"));

        var noFiles = new InMemoryFileSystem(new Dictionary<string, string>());

        var compiled = Compilation.OfFile(file, new CompilationOptions(), noFiles);

        Assert.False(compiled.TryGetValue(out _, out var error));
        Assert.Contains("does not exist", error!.Message);
    }

    [Fact]
    public void OnDiagnostic_ReceivesDiagnosticsAsTheyAreReported()
    {
        var reported = new List<Diagnostic>();

        var compilation = Compilation.OfText("{ out: missing }\n", new CompilationOptions { OnDiagnostic = reported.Add });

        Assert.Equal(compilation.Diagnostics.Items, reported);
        Assert.NotEmpty(reported);
    }
}
