using Compiler.Diagnostics;
using Compiler.Ir;
using Compiler.Parser;
using Compiler.Source;
using Compiler.Support;

namespace Compiler.Pipeline.Passes;

public sealed class ParsePass(DiagnosticsContainer diagnostics) : IPass
{
    public Stage Stage => Stage.Parse;

    public CompilationUnit Run(CompilationUnit program)
    {
        var module = Parsing.Parse(program.EntryFile, diagnostics);
        if (module is null)
        {
            if (!diagnostics.HasErrors)
                throw new BaroCompilationException("Parser failed but produced no diagnostic errors");
            return program;
        }

        return program with { Modules = new Dictionary<ModuleLocation, BaroModule> { [program.EntryLocation] = module } };
    }
}
