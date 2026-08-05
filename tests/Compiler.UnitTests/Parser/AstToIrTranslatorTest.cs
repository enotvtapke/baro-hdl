using Compiler.Lowerings;
using static Compiler.UnitTests.TestUtils;

namespace Compiler.UnitTests.Parser;

public class AstToIrTranslatorTest
{
    [Fact]
    public void BaroVisitor_Test()
    {
        var testDataPath = "Basic.trm";
        var source = ReadFromParserTestData(testDataPath);
        var module = Parse(source, testDataPath);
        Assert.Equal(source, BaroPrinter.Print(module));
    }
    
    private string ReadFromParserTestData(string testDataPath)
    {
        return ReadFromTestData(Path.Combine("Parser", testDataPath));
    }
}