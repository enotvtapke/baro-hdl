using Compiler.Diagnostics;
using Compiler.Pipeline;
using Compiler.Source;

namespace Compiler.UnitTests;

public class ProgramCompilerTest
{
    [Fact]
    public void ValidProgram_BecomesPlacedCircuit()
    {
        var compilation = ProgramCompiler.Compile("input a\ninput b\n{ sum: a + b }\n");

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
        var compilation = ProgramCompiler.Compile("{ out: missing }\n");

        Assert.Null(compilation.Circuit);
        Assert.Contains("At program/main.trm:1:", DiagnosticRenderer.RenderAll(compilation.Diagnostics));
    }

    [Fact]
    public void ImportFromOwnPackage_IsRejectedBecauseTextIsTheOnlyModule()
    {
        var compilation = ProgramCompiler.Compile("import \"/lib.trm\"\ninput a\n{ a }\n");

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

            var compilation = ProgramCompiler.Compile(
                "import \"geometry/vector.trm\"\ninput a\n{ out: Double(a) }\n", [new AbsolutePath(sourceRoot.FullName)]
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
        var compilation = ProgramCompiler.Compile("import \"geometry/vector.trm\"\ninput a\n{ a }\n");

        Assert.Null(compilation.Circuit);
        var error = Assert.Single(compilation.Diagnostics.Errors);
        Assert.Equal("Cannot resolve import 'geometry/vector.trm': package 'geometry' is not found", error.Message);
    }

    [Fact]
    public void CircuitBeyondBoxLimits_IsRejected()
    {
        var inputs = string.Concat(Enumerable.Range(0, 11).Select(index => $"input i{index}\n"));

        var compilation = ProgramCompiler.Compile($"{inputs}{{ out: i0 }}\n");

        Assert.Null(compilation.Circuit);
        Assert.Contains(compilation.Diagnostics.Errors, error => error.Message.Contains("input pins"));
    }

    [Fact]
    public void ExpansionLimit_StopsCompilation()
    {
        const string program = "macro inc(x) { x + 1 }\ninput a\n{ out: inc(inc(inc(a))) }\n";

        var compilation = ProgramCompiler.Compile(program, limits: new CompilerLimits { ExpansionLimit = 2 });

        Assert.Null(compilation.Circuit);
        Assert.Contains(compilation.Diagnostics.Errors, error => error.Message.StartsWith("Expansion limit of 2"));
    }
}
