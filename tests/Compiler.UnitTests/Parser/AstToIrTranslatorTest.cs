using Compiler.Lowerings;
using static Compiler.UnitTests.TestUtils;

namespace Compiler.UnitTests.Parser;

public class AstToIrTranslatorTest
{
    [Fact]
    public void BaroVisitor_Test()
    {
        var testDataPath = Path.Combine("Parser", "Basic.baro");
        var source = ReadFromTestData(testDataPath);
        var module = Parse(source, TestDataPath(testDataPath));
        Assert.Equal(source, BaroPrinter.Print(module));
    }
}