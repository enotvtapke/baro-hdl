using Compiler.Diagnostics;
using Compiler.Lowerings.NameResolution;
using Compiler.Netlist;
using Compiler.Pipeline;
using Compiler.Source;
using Compiler.Support;
using Compiler.Target;

namespace Compiler;

public sealed record Compilation(Circuit? Circuit, DiagnosticsContainer Diagnostics);

public static class ProgramCompiler
{
    public static Compilation Compile(string text, CompilerLimits? limits = null)
    {
        var diagnostics = new DiagnosticsContainer();
        var context = new CompilationContext(
            diagnostics, new SourceManager(new NoFileSystem()), new SymbolFactory(), limits ?? new CompilerLimits()
        );
        var program = new Pipeline.Pipeline(context).Run(new CompilationUnit(Constants.InMemorySourceFile(text)));
        var circuit = diagnostics.HasErrors
            ? null
            : Circuit.Place(new IrToNetlistTranslator().Translate(program.EntryModule), diagnostics);
        return new Compilation(circuit, diagnostics);
    }
}
