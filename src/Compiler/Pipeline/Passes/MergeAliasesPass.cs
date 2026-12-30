using Compiler.Diagnostics;
using Compiler.Ir;
using Compiler.Lowerings;
using Compiler.Source;

namespace Compiler.Pipeline.Passes;

public sealed class MergeAliasesPass(DiagnosticsContainer diagnostics) : IPass
{
    public Stage Stage => Stage.MergeAliases;

    public CompilationUnit Run(CompilationUnit program)
    {
        var merger = new AliasMerger(diagnostics);

        return program with
        {
            Modules = new Dictionary<ModuleLocation, BaroModule>
            {
                [program.EntryLocation] = merger.VisitBaroModule(program.EntryModule),
                [program.PreludeModule.SourceSection.SourceModule.Location] = program.PreludeModule
            }
        };
    }
}
