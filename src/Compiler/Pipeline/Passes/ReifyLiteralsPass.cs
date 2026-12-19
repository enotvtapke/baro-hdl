using Compiler.Ir;
using Compiler.Lowerings;
using Compiler.Lowerings.NameResolution;
using Compiler.Source;

namespace Compiler.Pipeline.Passes;

public sealed class ReifyLiteralsPass(SymbolFactory symbols) : IPass
{
    public Stage Stage => Stage.ReifyLiterals;

    public CompilationUnit Run(CompilationUnit program)
    {
        var memoryDef = program.PreludeModule.GlobalDefinitions.OfType<BaroBuiltInDefinition>()
            .First(d => d.Kind == BuiltIn.Memory);
        var reifier = new LiteralsReifier(memoryDef, symbols);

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
