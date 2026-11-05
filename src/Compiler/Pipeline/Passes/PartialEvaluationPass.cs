using Compiler.Diagnostics;
using Compiler.Ir;
using Compiler.Lowerings.NameResolution;
using Compiler.Lowerings.PartialEvaluation;
using Compiler.Source;

namespace Compiler.Pipeline.Passes;

public sealed class PartialEvaluationPass(
    DiagnosticsContainer diagnostics,
    SymbolFactory symbols
) : IPass
{
    public Stage Stage => Stage.PartialEvaluation;

    public CompilationUnit Run(CompilationUnit program)
    {
        var liftHelper = new LiftHelper(diagnostics, symbols);
        var evaluator = new PartialEvaluator(diagnostics, liftHelper, symbols);

        var v = evaluator.VisitBaroModule(program.EntryModule);

        var m = new BaroModule([], [], program.EntryModule.Main with
        {
            Body = program.EntryModule.Main.Body with
            {
                Statements = new List<IBaroStatement>(liftHelper.Program),
                Expression = liftHelper.Lift(v, program.EntryModule.SourceSection)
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
