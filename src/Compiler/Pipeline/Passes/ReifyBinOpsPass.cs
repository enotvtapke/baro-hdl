using Compiler.Ir;
using Compiler.Lowerings;
using Compiler.Source;

namespace Compiler.Pipeline.Passes;

public sealed class ReifyBinOpsPass : IPass
{
    public Stage Stage => Stage.ReifyBinOps;

    public CompilationUnit Run(CompilationUnit program)
    {
        var reifier = new BinOpReifier(program.PreludeModule);

        return program with
        {
            Modules = new Dictionary<ModuleLocation, BaroModule>
            {
                [program.EntryLocation] = reifier.VisitBaroModule(program.EntryModule),
                [program.PreludeModule.SourceSection.SourceModule.Location] = program.PreludeModule
            }
        };
    }
}
