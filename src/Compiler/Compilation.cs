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
    public CompilationGoal Goal { get; init; } = CompilationGoal.Circuit;
    public Stage? StopAfter { get; init; }
    public Action<Diagnostic>? OnDiagnostic { get; init; }
    public Action<IPass, CompilationUnit>? AfterPass { get; init; }
}

public sealed class Compilation
{
    private Compilation(SourceModule entry, SourceManager sources, CompilationOptions options)
    {
        Diagnostics = new DiagnosticsContainer(options.OnDiagnostic);
        var context = new CompilationContext(Diagnostics, sources, new SymbolFactory(), options.Limits);
        Program = new Pipeline.Pipeline(context).Run(new CompilationUnit(entry), options.StopAfter, options.AfterPass);

        var lowered = !Diagnostics.HasErrors && options.StopAfter is null;
        if (lowered && options.Goal != CompilationGoal.Ir)
            Netlist = new IrToNetlistTranslator().Translate(Program.EntryModule);
        if (Netlist is not null && options.Goal == CompilationGoal.Circuit)
            Circuit = Circuit.Place(Netlist, Diagnostics);
    }

    public DiagnosticsContainer Diagnostics { get; }

    public CompilationUnit Program { get; }

    public Netlist.Netlist? Netlist { get; }

    public Circuit? Circuit { get; }

    public static Compilation OfText(string text, CompilationOptions? options = null)
    {
        options ??= new CompilationOptions();
        return new Compilation(
            Constants.InMemorySourceModule(text), new SourceManager(options.SourceRoots, new FileSystem()), options
        );
    }

    public static Result<Compilation> OfFile(AbsolutePath file, CompilationOptions options, IFileSystem fileSystem)
    {
        var sources = new SourceManager(options.SourceRoots, fileSystem);
        return sources.Load(sources.ToModule(file)).TryGetValue(out var entry, out var error)
            ? new Success<Compilation>(new Compilation(entry, sources, options))
            : new Fail<Compilation>(error);
    }
}
