using Compiler.Diagnostics;
using Compiler.Ir;
using Compiler.Lowerings;
using Compiler.Lowerings.NameResolution;
using Compiler.Source;

namespace Compiler.Pipeline.Passes;

public sealed class InterpretConstsPass(
    DiagnosticsContainer diagnostics,
    SymbolFactory symbols
) : IPass
{
    public Stage Stage => Stage.InterpretConsts;

    public CompilationUnit Run(CompilationUnit program)
    {
        var resolver = new ConstInterpreter(diagnostics, symbols);

        var v = resolver.VisitBaroModule(program.EntryModule);

        var m = new BaroModule([], [], program.EntryModule.Main with
        {
            Body = program.EntryModule.Main.Body with
            {
                Statements = [],
                Expression = ConstInterpreter.Reify(v)
            }
        }) { SourceSection = program.EntryModule.SourceSection };
        
        
        return program with
        {
            Modules = new Dictionary<AbsolutePath, BaroModule>()
            {
                [program.EntryPath] = m
            }
        };
    }
}
