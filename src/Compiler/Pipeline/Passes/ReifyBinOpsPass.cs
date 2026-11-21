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
            Modules = new Dictionary<AbsolutePath, BaroModule>
            {
                [program.EntryPath] = reifier.VisitBaroModule(program.EntryModule),
                [program.PreludeModule.SourceSection.SourceFile.Path] = program.PreludeModule
            }
        };
    }
}
