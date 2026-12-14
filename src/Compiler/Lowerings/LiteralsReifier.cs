using Compiler.Ir;
using Compiler.Support;
using static Compiler.Support.IrBuilders;

namespace Compiler.Lowerings;

// TODO replace equals literals with one memory component
public class LiteralsReifier(BaroBuiltInDefinition memoryDef) : BaroTransformer
{
    public override BaroNode VisitBaroCall(BaroCall node) =>
        node with { Arguments = node.Arguments.Select(VisitAndCast).ToList() };

    public override BaroNode VisitBaroIntLiteral(BaroIntLiteral node) => Memory(node);

    public override BaroNode VisitBaroFloatLiteral(BaroFloatLiteral node) => Memory(node);

    public override BaroNode VisitBaroStringLiteral(BaroStringLiteral node) => Memory(node);

    public override BaroNode VisitBaroBoolLiteral(BaroBoolLiteral node) =>
        Memory(new BaroStringLiteral(node.Value ? "1" : "0") { SourceSection = node.SourceSection });

    private BaroCall Memory(IBaroStaticLiteral value) => BuiltInCall(memoryDef, value.SourceSection, [value], []);
}