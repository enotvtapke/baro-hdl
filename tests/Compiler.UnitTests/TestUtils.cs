using Antlr4.Runtime;
using Compiler.Diagnostics;
using Compiler.FileSystem;
using Compiler.Ir;
using Compiler.Parser;
using Compiler.Parser.Generated;

namespace Compiler.UnitTests;

internal static class TestUtils
{
    internal static BaroModule Parse(string text, string path="/tmp/Fake.trm")
    {
        var sourceFile = new SourceFile(new AbsolutePath(path), text);
        var diagnostics = new DiagnosticsContainer();
        
        var lexer = new BaroLexer(new AntlrInputStream(text));
        var parser = new BaroParser(new CommonTokenStream(lexer));
        var tree = parser.baroModule();
        
        if (parser.NumberOfSyntaxErrors > 0)
        {
            throw new InvalidOperationException($"Parsing failed: {parser.NumberOfSyntaxErrors} syntax error(s).");
        }

        return new AstToIrTranslator(diagnostics, sourceFile).VisitBaroModule(tree);
    }
    
    internal static string TestDataPath(string testDataPath) =>
        Path.Combine(
            AppContext.BaseDirectory,
            "TestData",
            testDataPath
        );

    internal static string ReadFromTestData(string testDataPath) =>
        File.ReadAllText(TestDataPath(testDataPath));
}