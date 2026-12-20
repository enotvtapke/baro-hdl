using Compiler.Ir;
using Compiler.Lowerings;
using Compiler.Lowerings.NameResolution;
using Compiler.Source;
using static Compiler.UnitTests.TestUtils;

namespace Compiler.UnitTests.Lowerings;

public class BaroPrinterTest
{
    [Fact]
    public void Print_FormatsWholeModule()
    {
        const string source = """
                              import "std/math.baro"
                                import   "std/io.baro"   as io

                              const THRESHOLD =   "85"
                              
                              const LIMIT = 3

                              
                              pub macro SmartSensor(tempIn) {
                                      isCritical = Greater(tempIn, THRESHOLD)
                                  {alarmOut:isCritical,   displayOut:tempIn}
                              }

                                input waterTemp
                              monitor = SmartSensor(waterTemp)
                              
                              siren = monitor.alarmOut
                                { siren }
                              """;

        Assert.Equal(
            """
            import "std/math.baro"
            import "std/io.baro" as io

            const THRESHOLD = "85"
            const LIMIT = 3

            pub macro SmartSensor(tempIn) {
                isCritical = Greater(tempIn, THRESHOLD)
                { alarmOut: isCritical, displayOut: tempIn }
            }

            input waterTemp

            monitor = SmartSensor(waterTemp)
            siren = monitor.alarmOut
            { siren: siren }

            """,
            BaroPrinter.Print(Parse(source))
        );
    }
    
    [Fact]
    public void Print_MinimalModule()
    {
        const string source = "";

        Assert.Equal("{}\n", BaroPrinter.Print(Parse(source)));
    }

    [Theory]
    // Precedence is preserved without redundant parentheses.
    [InlineData("x = (a + b) * c", "x = (a + b) * c")]
    [InlineData("x = a + b * c", "x = a + b * c")]
    [InlineData("x = (a * b) + c", "x = a * b + c")]
    // Left-associativity: the right operand of a same-precedence node needs parentheses.
    [InlineData("x = a - (b - c)", "x = a - (b - c)")]
    [InlineData("x = (a - b) - c", "x = a - b - c")]
    [InlineData("x = a || b && c ^^ d", "x = a || b && c ^^ d")]
    [InlineData("x = (a || b) && c", "x = (a || b) && c")]
    // Pin access binds tighter than any operator.
    [InlineData("x = (a + b).out", "x = (a + b).out")]
    [InlineData("x = a.out + b.out", "x = a.out + b.out")]
    // Calls and their argument lists.
    [InlineData("x=F[s=1,t=2](a,b)", "x = F[s = 1, t = 2](a, b)")]
    [InlineData("x=F()", "x = F()")]
    public void Print_RoundTripsExpressions(string source, string expected) =>
        Assert.Equal(expected + "\n{}\n", BaroPrinter.Print(Parse(source + "\n{}")));

    [Fact]
    public void Print_IsIdempotent()
    {
        const string source = """
                              pub macro M[gain = 2 * 3](a, b = "1") {
                                  o = (a && b) == gain
                                  { o, unit: {} }
                              }

                              {}
                              """;

        var once = BaroPrinter.Print(Parse(source));
        Assert.Equal(once, BaroPrinter.Print(Parse(once)));
    }

    [Fact]
    public void Print_RendersNodesWithoutSurfaceSyntax()
    {
        var section = new SourceSection(1, 0, 0, 0, new SourceModule(new ModuleLocation(new FolderPackage(new AbsolutePath("/tmp")), "Fake.baro"), ""));
        var wire = new BaroReference(new BaroIdentifier("a") { SourceSection = section })
            { SourceSection = section };

        Assert.Equal(
            "Merge(!a, _, 1.5, 2.0)",
            BaroPrinter.Print(new BaroWireMerge([
                new BaroUnaryOp(UnaryOp.Not, wire) { SourceSection = section },
                new BaroNotConnectedLiteral { SourceSection = section },
                new BaroFloatLiteral(1.5) { SourceSection = section },
                new BaroFloatLiteral(2.0) { SourceSection = section }
            ]) { SourceSection = section })
        );
    }

    [Fact]
    public void Print_RendersBuiltInDefinition()
    {
        var section = new SourceSection(1, 0, 0, 0, new SourceModule(new ModuleLocation(new FolderPackage(new AbsolutePath("/tmp")), "Fake.baro"), ""));

        var withSettings = new BaroBuiltInDefinition(
            BuiltIn.Delay,
            [Param("delay", new BaroIntLiteral(1) { SourceSection = section })],
            [Param("signal_in"), Param("set_delay", new BaroNotConnectedLiteral { SourceSection = section })],
            [Id("signal_out")]
        ) { SourceSection = section };
        var withoutOutputs = new BaroBuiltInDefinition(BuiltIn.Abs, [], [Param("signal_in")], [])
            { SourceSection = section };

        Assert.Equal(
            "builtin macro Delay[delay = 1](signal_in, set_delay = _) -> { signal_out }",
            BaroPrinter.Print(withSettings)
        );
        Assert.Equal("builtin macro Abs(signal_in) -> {}", BaroPrinter.Print(withoutOutputs));
        return;

        BaroIdentifier Id(string name) => new(name) { SourceSection = section };

        BaroParameter Param(string name, IBaroExpression? defaultValue = null) =>
            new(Id(name), defaultValue) { SourceSection = section };
    }
}
