using Compiler.Diagnostics;
using Compiler.Lowerings.Checks;

namespace Compiler.Pipeline.Passes;

public class CheckNoRecursionPass(
    DiagnosticsContainer diagnostics
) : IPass
{
    public Stage Stage => Stage.CheckNoRecursion;

    public CompilationUnit Run(CompilationUnit program)
    {
        new NoRecursionChecker(diagnostics).Check(program.EntryModule.Main.Symbol!);
        return program;
    }
}