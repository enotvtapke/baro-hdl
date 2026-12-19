using Compiler.Diagnostics;
using Compiler.Ir;
using Compiler.Lowerings.NameResolution;
using Compiler.Lowerings.PartialEvaluation;
using Compiler.Source;

namespace Compiler.Pipeline.Passes;

public sealed class PartialEvaluationPass(
    DiagnosticsContainer diagnostics,
    SymbolFactory symbols,
    CompilerLimits limits
) : IPass
{
    public Stage Stage => Stage.PartialEvaluation;

    public CompilationUnit Run(CompilationUnit program)
    {
        var residualBuilder = new ResidualBuilder(diagnostics, symbols);
        var evaluator = new PartialEvaluator(diagnostics, residualBuilder, limits);

        var result = evaluator.VisitBaroModule(program.EntryModule);

        var module = new BaroModule([], [], program.EntryModule.Main with
        {
            Body = program.EntryModule.Main.Body with
            {
                Statements = new List<IBaroStatement>(residualBuilder.Statements),
                Expression = residualBuilder.Materialize(result, program.EntryModule.Main.Body.Expression.SourceSection)
            }
        }) { SourceSection = program.EntryModule.SourceSection };
        
        return program with
        {
            Modules = new Dictionary<ModuleLocation, BaroModule>
            {
                [program.EntryLocation] = module,
                [program.PreludeModule.SourceSection.SourceModule.Location] = program.PreludeModule
            }
        };
    }
}
