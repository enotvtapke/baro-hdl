using Antlr4.Runtime;
using Compiler.Diagnostics;
using Compiler.Ir;
using Compiler.Parser.Generated;
using Compiler.Source;

namespace Compiler.Parser;

public static class Parsing
{
    public static BaroModule? Parse(SourceFile sourceFile, DiagnosticsContainer diagnostics)
    {
        var errorListener = new DiagnosticsErrorListener(diagnostics, sourceFile);

        var lexer = new BaroLexer(new AntlrInputStream(sourceFile.Text));
        lexer.RemoveErrorListeners();
        lexer.AddErrorListener(errorListener);

        var parser = new BaroParser(new CommonTokenStream(lexer));
        parser.RemoveErrorListeners();
        parser.AddErrorListener(errorListener);

        var tree = parser.baroModule();
        if (errorListener.ErrorCount > 0) return null;

        return new AstToIrTranslator(diagnostics, sourceFile).VisitBaroModule(tree);
    }
}
