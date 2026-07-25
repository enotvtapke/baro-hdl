using Antlr4.Runtime;
using Compiler.Diagnostics;
using Compiler.Ir;
using Compiler.Parser;
using Compiler.Parser.Generated;
using Xunit.Abstractions;

namespace Compiler.UnitTests.Parser;

public class BaroVisitorTest
{
    private readonly ITestOutputHelper _testOutputHelper;

    public BaroVisitorTest(ITestOutputHelper testOutputHelper)
    {
        _testOutputHelper = testOutputHelper;
    }

    [Fact]
    public void BaroVisitor_Test()
    {
        _testOutputHelper.WriteLine(ParseFromTestData("Basic.trm").ToString());
    }

    private BaroModule ParseFromTestData(string testDataPath)
    {
        var fullPath = Path.Combine(
            AppContext.BaseDirectory, 
            "TestData",
            "Parser",
            testDataPath
        );

        return Parse(File.ReadAllText(fullPath), fullPath);
    }

    private BaroModule Parse(string text, string path="path/Tmp.trm")
    {
        var sourceFile = new SourceFile(path, text);
        var diagnostics = new DiagnosticsContainer();
        
        var lexer = new BaroLexer(new AntlrInputStream(text));
        var parser = new BaroParser(new CommonTokenStream(lexer));
        var tree = parser.baroModule();
        
        if (parser.NumberOfSyntaxErrors > 0)
        {
            throw new InvalidOperationException($"Parsing failed: {parser.NumberOfSyntaxErrors} syntax error(s).");
        }

        return new BaroVisitor(diagnostics, sourceFile).VisitBaroModule(tree);
    }
}