using Antlr4.Runtime;
using Compiler.Diagnostics;
using Compiler.Ir;
using Compiler.Parser.Generated;
using Compiler.Source;

namespace Compiler.Parser;

public static class Parsing
{
    internal static BaroModule Parse(SourceFile sourceFile, DiagnosticsContainer diagnostics)
    {
        var lexer = new BaroLexer(new AntlrInputStream(sourceFile.Text));
        var parser = new BaroParser(new CommonTokenStream(lexer));
        var tree = parser.baroModule();

        return new AstToIrTranslator(diagnostics, sourceFile).VisitBaroModule(tree);
    }
}