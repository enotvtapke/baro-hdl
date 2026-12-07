using Compiler.Diagnostics;
using Compiler.Lowerings.Checks;

namespace Compiler.Pipeline.Passes;

public sealed class CheckOutputSelectionPass(
    DiagnosticsContainer diagnostics
) : IPass
{
    public Stage Stage => Stage.CheckOutputSelection;

    public CompilationUnit Run(CompilationUnit program)
    {
        new OutputSelectionChecker(diagnostics).Check(program.EntryModule.Main);
        return program;
    }
}
