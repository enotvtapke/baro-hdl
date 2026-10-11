using Compiler.Diagnostics;
using Compiler.Lowerings.NameResolution;

namespace Compiler.Pipeline.Passes;

public sealed class ResolveVariablesPass(DiagnosticsContainer diagnostics, SymbolFactory symbols) : IPass
{
    public Stage Stage => Stage.ResolveVariables;

    public CompilationUnit Run(CompilationUnit program)
    {
        var resolver = new BaroVariablesResolver(program.Modules, symbols, diagnostics);

        return program with
        {
            Modules = program.Modules.ToDictionary(e => e.Key, e => resolver.VisitBaroModule(e.Value))
        };
    }
}
