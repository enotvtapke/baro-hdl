using Compiler.Diagnostics;
using Compiler.Lowerings.NameResolution;
using Compiler.Pipeline;
using Compiler.Source;
using Compiler.Target;

namespace Compiler.UnitTests;

public class CompilationTest
{
    [Fact]
    public void ValidProgram_GivesCircuit()
    {
        var result = Compilation.OfText("input a\ninput b\n{ sum: a + b }\n");

        Assert.Empty(result.Diagnostics.Items);
        var circuit = Assert.IsType<CircuitResult>(result).Circuit;
        var adder = Assert.Single(circuit.Netlist.Components);
        Assert.Contains(adder, circuit.Layout.Components.Keys);
        Assert.Equal(["a", "b"], circuit.Netlist.Inputs.Select(input => input.Name));
        Assert.Equal(["sum"], circuit.Netlist.Outputs.Select(output => output.Name));
    }

    [Fact]
    public void FeedbackLoop_IsPlacedInColumnsAlongItsForwardWires()
    {
        var result = Compilation.OfText("input set\ninput reset\nheld = set || kept\nkept = held && !reset\n{ held }\n");

        Assert.Empty(result.Diagnostics.Items);
        var circuit = Assert.IsType<CircuitResult>(result).Circuit;
        Assert.Equal([BuiltIn.Not, BuiltIn.And, BuiltIn.Or], circuit.Netlist.Components.Select(component => component.Kind));
        var columns = circuit.Netlist.Components.Select(component => circuit.Layout.Components[component].X).ToList();
        Assert.Equal(columns.Distinct().Order(), columns);
    }

    [Fact]
    public void ComponentFeedingItself_GivesCircuit()
    {
        var result = Compilation.OfText("counter = Memory[Value = 0](counter + 1)\n{ counter }\n");

        Assert.Empty(result.Diagnostics.Items);
        var circuit = Assert.IsType<CircuitResult>(result).Circuit;
        Assert.Equal(circuit.Netlist.Components.Count, circuit.Layout.Components.Count);
    }

    [Fact]
    public void InvalidProgram_HasDiagnosticsAtInMemoryFile()
    {
        var result = Compilation.OfText("{ out: missing }\n");

        Assert.IsType<FailResult>(result);
        Assert.Contains("At program/main.baro:1:", DiagnosticRenderer.RenderAll(result.Diagnostics));
    }

    [Fact]
    public void ImportFromOwnPackage_IsRejectedBecauseTextIsTheOnlyModule()
    {
        var result = Compilation.OfText("import \"/lib.baro\"\ninput a\n{ a }\n");

        Assert.IsType<FailResult>(result);
        var error = Assert.Single(result.Diagnostics.Errors);
        Assert.Equal("Cannot resolve import '/lib.baro': package 'program' has no modules to import", error.Message);
    }

    [Fact]
    public void ImportOfPackage_ReadsModuleFromSourceRoot()
    {
        var sourceRoot = Directory.CreateTempSubdirectory("baro-packages");
        try
        {
            Directory.CreateDirectory(Path.Combine(sourceRoot.FullName, "geometry"));
            File.WriteAllText(Path.Combine(sourceRoot.FullName, "geometry", "vector.baro"), "pub macro Double(x) = x + x\n");

            var result = Compilation.OfText(
                "import \"geometry/vector.baro\"\ninput a\n{ out: Double(a) }\n",
                new CompilationOptions { SourceRoots = [new AbsolutePath(sourceRoot.FullName)] }
            );

            Assert.Empty(result.Diagnostics.Items);
            Assert.Single(Assert.IsType<CircuitResult>(result).Circuit.Netlist.Components);
        }
        finally
        {
            sourceRoot.Delete(recursive: true);
        }
    }

    [Fact]
    public void ImportOfPackage_FailsWithoutSourceRoots()
    {
        var result = Compilation.OfText("import \"geometry/vector.baro\"\ninput a\n{ a }\n");

        Assert.IsType<FailResult>(result);
        var error = Assert.Single(result.Diagnostics.Errors);
        Assert.Equal("Cannot resolve import 'geometry/vector.baro': package 'geometry' is not found", error.Message);
    }

    [Fact]
    public void CircuitBeyondBoxLimits_IsRejected()
    {
        var inputs = string.Concat(Enumerable.Range(0, 11).Select(index => $"input i{index}\n"));

        var result = Compilation.OfText($"{inputs}{{ out: i0 }}\n");

        Assert.IsType<FailResult>(result);
        Assert.Contains(result.Diagnostics.Errors, error => error.Message.Contains("input pins"));
    }

    [Fact]
    public void BoxCapacity_DecidesHowManyComponentsFit()
    {
        var chain = string.Concat(Enumerable.Range(1, 65).Select(index => $"m{index} = Memory(m{index - 1})\n"));
        var program = $"input m0\n{chain}{{ out: m65 }}\n";

        var vanilla = Compilation.OfText(program);
        var large = Compilation.OfText(program, new CompilationOptions { BoxCapacity = new CircuitBoxCapacity(65, 64, 10, 10) });
        var shortOfWires = Compilation.OfText(program, new CompilationOptions { BoxCapacity = new CircuitBoxCapacity(65, 63, 10, 10) });

        Assert.Contains(vanilla.Diagnostics.Errors, error => error.Message.Contains("holds at most 64"));
        Assert.Equal(65, Assert.IsType<CircuitResult>(large).Circuit.Netlist.Components.Count);
        Assert.Contains(shortOfWires.Diagnostics.Errors, error => error.Message.Contains("holds at most 63"));
    }

    [Fact]
    public void BoxCapacity_DecidesHowManyPinsThereAre()
    {
        var inputs = string.Concat(Enumerable.Range(0, 16).Select(index => $"input i{index}\n"));
        var outputs = string.Join(", ", Enumerable.Range(0, 16).Select(index => $"o{index}: i{index}"));
        var program = $"{inputs}{{ {outputs} }}\n";

        var vanilla = Compilation.OfText(program);
        var large = Compilation.OfText(program, new CompilationOptions { BoxCapacity = new CircuitBoxCapacity(64, 320, 16, 16) });
        var oneShort = Compilation.OfText(program, new CompilationOptions { BoxCapacity = new CircuitBoxCapacity(64, 320, 16, 15) });

        Assert.Contains(vanilla.Diagnostics.Errors, error => error.Message.Contains("has only 10 input pins"));
        Assert.Equal(16, Assert.IsType<CircuitResult>(large).Circuit.Netlist.Outputs.Count);
        Assert.Contains(oneShort.Diagnostics.Errors, error => error.Message.Contains("has only 15 output pins"));
    }

    [Fact]
    public void ExpansionLimit_StopsCompilation()
    {
        const string program = "macro inc(x) { x + 1 }\ninput a\n{ out: inc(inc(inc(a))) }\n";

        var result = Compilation.OfText(
            program, new CompilationOptions { Limits = new CompilerLimits { ExpansionLimit = 2 } }
        );

        Assert.IsType<FailResult>(result);
        Assert.Contains(result.Diagnostics.Errors, error => error.Message.StartsWith("Expansion limit of 2"));
    }

    [Fact]
    public void NetlistGoal_GivesNetlistWithoutCheckingCircuitLimits()
    {
        var inputs = string.Concat(Enumerable.Range(0, 11).Select(index => $"input i{index}\n"));

        var result = Compilation.OfText(
            $"{inputs}{{ out: i0 }}\n", new CompilationOptions { Goal = CompilationGoal.Netlist }
        );

        Assert.Empty(result.Diagnostics.Items);
        Assert.Equal(11, Assert.IsType<NetlistResult>(result).Netlist.Inputs.Count);
    }

    [Fact]
    public void StopAfter_GivesIrAsOfThatStage()
    {
        var result = Compilation.OfText(
            "macro inc(x) { x + 1 }\ninput a\n{ out: inc(a) }\n", new CompilationOptions { StopAfter = Stage.Parse }
        );

        Assert.Empty(result.Diagnostics.Items);
        Assert.Single(Assert.IsType<IrResult>(result).Program.EntryModule.GlobalDefinitions);
    }

    [Fact]
    public void OfFile_FailsWhenFileCannotBeRead()
    {
        var file = new AbsolutePath(Path.Combine(Path.GetTempPath(), "Missing.baro"));
        var noFiles = new InMemoryFileSystem(new Dictionary<string, string>());

        var compiled = Compilation.OfFile(file, new CompilationOptions(), noFiles);

        Assert.False(compiled.TryGetValue(out _, out var error));
        Assert.Contains("does not exist", error!.Message);
    }

    [Fact]
    public void OnDiagnostic_ReceivesDiagnosticsAsTheyAreReported()
    {
        var reported = new List<Diagnostic>();

        var result = Compilation.OfText("{ out: missing }\n", new CompilationOptions { OnDiagnostic = reported.Add });

        Assert.Equal(result.Diagnostics.Items, reported);
        Assert.NotEmpty(reported);
    }
}
