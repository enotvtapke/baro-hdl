using Compiler.Diagnostics;
using Compiler.Lowerings.NameResolution;
using Compiler.Netlist;
using Compiler.Pipeline;
using Compiler.Source;
using Compiler.Support;
using Compiler.Target;

namespace Compiler;

public enum CompilationGoal
{
    Ir,
    Netlist,
    Circuit
}

public sealed record CompilationOptions
{
    public IReadOnlyList<AbsolutePath> SourceRoots { get; init; } = [];
    public CompilerLimits Limits { get; init; } = new();
    public CircuitBoxCapacity BoxCapacity { get; init; } = CircuitBoxCapacity.Vanilla;
    public CompilationGoal Goal { get; init; } = CompilationGoal.Circuit;
    public Stage? StopAfter { get; init; }
    public Action<Diagnostic>? OnDiagnostic { get; init; }
    public Action<IPass, CompilationUnit>? AfterPass { get; init; }
}

public interface ICompilationResult
{
    DiagnosticsContainer Diagnostics { get; }
}

public sealed record FailResult(DiagnosticsContainer Diagnostics) : ICompilationResult;

public sealed record IrResult(CompilationUnit Program, DiagnosticsContainer Diagnostics) : ICompilationResult;

public sealed record NetlistResult(Netlist.Netlist Netlist, DiagnosticsContainer Diagnostics) : ICompilationResult;

public sealed record CircuitResult(Circuit Circuit, DiagnosticsContainer Diagnostics) : ICompilationResult;

public static class Compilation
{
    public static ICompilationResult OfText(string text, CompilationOptions? options = null)
    {
        options ??= new CompilationOptions();
        var sources = new SourceManager(options.SourceRoots, new FileSystem());
        return Compile(Constants.InMemorySourceModule(text), sources, options);
    }

    public static Result<ICompilationResult> OfFile(AbsolutePath file, CompilationOptions options, IFileSystem fileSystem)
    {
        var sources = new SourceManager(options.SourceRoots, fileSystem);
        return sources.Load(sources.ToModule(file)).TryGetValue(out var entry, out var error)
            ? new Success<ICompilationResult>(Compile(entry, sources, options))
            : new Fail<ICompilationResult>(error);
    }

    private static ICompilationResult Compile(SourceModule entry, SourceManager sources, CompilationOptions options)
    {
        var diagnostics = new DiagnosticsContainer(options.OnDiagnostic);
        var context = new CompilationContext(diagnostics, sources, new SymbolFactory(), options.Limits);
        var program = new Pipeline.Pipeline(context).Run(new CompilationUnit(entry), options.StopAfter, options.AfterPass);
        if (diagnostics.HasErrors) return new FailResult(diagnostics);
        if (options.StopAfter is not null || options.Goal == CompilationGoal.Ir) return new IrResult(program, diagnostics);

        var netlist = new IrToNetlistTranslator().Translate(program.EntryModule);
        if (options.Goal == CompilationGoal.Netlist) return new NetlistResult(netlist, diagnostics);

        return Circuit.Place(netlist, diagnostics, options.BoxCapacity) is { } circuit
            ? new CircuitResult(circuit, diagnostics)
            : new FailResult(diagnostics);
    }
}
