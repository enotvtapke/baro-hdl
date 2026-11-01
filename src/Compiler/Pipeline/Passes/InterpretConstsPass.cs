using Compiler.Diagnostics;
using Compiler.Ir;
using Compiler.Lowerings;
using Compiler.Lowerings.PartialEvaluation;
using Compiler.Source;

namespace Compiler.Pipeline.Passes;

public sealed class InterpretConstsPass(
    DiagnosticsContainer diagnostics
) : IPass
{
    public Stage Stage => Stage.InterpretConsts;

    public CompilationUnit Run(CompilationUnit program)
    {
        var resolver = new ConstInterpreter(diagnostics);

        var v = resolver.VisitBaroModule(program.EntryModule);

        var m = new BaroModule([], [], program.EntryModule.Main with
        {
            Body = program.EntryModule.Main.Body with
            {
                Statements = [],
                Expression = InterpreterUtils.Lift(v, program.EntryModule.SourceSection)
            }
        }) { SourceSection = program.EntryModule.SourceSection };
        
        
        return program with
        {
            Modules = new Dictionary<AbsolutePath, BaroModule>
            {
                [program.EntryPath] = m
            }
        };
    }
}
