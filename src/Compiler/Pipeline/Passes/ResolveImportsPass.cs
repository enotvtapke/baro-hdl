using Compiler.Diagnostics;
using Compiler.Lowerings.NameResolution;
using Compiler.Source;
using Compiler.Support;

namespace Compiler.Pipeline.Passes;

public sealed class ResolveImportsPass(
    DiagnosticsContainer diagnostics,
    SourceManager sources,
    SymbolFactory symbols
) : IPass
{
    public Stage Stage => Stage.ResolveImports;

    public CompilationUnit Run(CompilationUnit program)
    {
        var modules = new BaroImportsResolver(diagnostics, sources, symbols).Resolve(program.EntryModule);

        if (!diagnostics.HasErrors && modules.Any(e => e.Value is null))
            throw new BaroCompilationException(
                "Imports resolution failed to resolve an import but produced no diagnostic errors");

        return program with
        {
            Modules = modules
                .Where(e => e.Value is not null)
                .ToDictionary(e => e.Key, e => e.Value!)
        };
    }
}
