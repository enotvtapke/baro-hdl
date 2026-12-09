using Compiler.Ir;
using Compiler.Support;
using static Compiler.Support.IrBuilders;

namespace Compiler.Lowerings;

// TODO replace equals literals with one memory component
public class LiteralsReifier(BaroBuiltInDefinition memoryDef) : BaroTransformer
{
    private bool _isStatic;

    public override BaroNode VisitBaroCall(BaroCall node)
    {
        var callee = VisitAndCast(node.Callee);
        _isStatic = true;
        var settings = node.Settings.Select(VisitAndCast).ToList();
        _isStatic = false;
        var arguments = node.Arguments.Select(VisitAndCast).ToList();
        return node with { Callee = callee, Settings = settings, Arguments = arguments };
    }

    public override BaroCallArgument VisitBaroCallArgument(BaroCallArgument node)
    {
        if (_isStatic) return node;
        return node with { Expression = Reify(node.Expression) };
    }

    private IBaroExpression Reify(IBaroExpression expr) =>
        expr switch
        {
            BaroFloatLiteral baroFloatLiteral => MemoryCall(baroFloatLiteral),
            BaroIntLiteral baroIntLiteral => MemoryCall(baroIntLiteral),
            BaroStringLiteral baroStringLiteral => MemoryCall(baroStringLiteral),
            BaroBoolLiteral baroBoolLiteral => MemoryCall(baroBoolLiteral),
            BaroNotConnectedLiteral baroNotConnectedLiteral => baroNotConnectedLiteral,
            BaroWireMerge baroWireMerge => baroWireMerge with { Wires = baroWireMerge.Wires.Select(Reify).ToList() },
            BaroReference baroReference => baroReference,
            BaroMemberAccess baroMemberAccess => baroMemberAccess,
            BaroCall baroCall => VisitAndCast(baroCall),
            _ => throw new BaroCompilationException($"Unexpected expression at literals reify: {expr}")
        };

    private BaroCall MemoryCall(IBaroStaticLiteral literal) => 
        BuiltInCall(memoryDef, literal.SourceSection, [literal], []);
}