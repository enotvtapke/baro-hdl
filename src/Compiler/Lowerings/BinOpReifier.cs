using Compiler.Ir;
using Compiler.Lowerings.NameResolution;
using static Compiler.Support.IrBuilders;

namespace Compiler.Lowerings;

public class BinOpReifier(BaroModule prelude) : BaroTransformer
{
    public override BaroNode VisitBaroBinaryOp(BaroBinaryOp node)
    {
        return node.Op switch
        {
            BinaryOp.Add => BaroCall(BuiltIn.Adder, node),
            BinaryOp.Sub => BaroCall(BuiltIn.Subtract, node),
            BinaryOp.Mul => BaroCall(BuiltIn.Multiply, node),
            BinaryOp.Div => BaroCall(BuiltIn.Divide, node),
            BinaryOp.Mod => BaroCall(BuiltIn.Modulo, node),
            // TODO Support the rest of operations
            // BinaryOp.And => expr,
            // BinaryOp.Or => expr,
            // BinaryOp.Xor => expr,
            // BinaryOp.Greater => expr,
            // BinaryOp.GreaterEqual => expr,
            // BinaryOp.Less => expr,
            // BinaryOp.LessEqual => expr,
            // BinaryOp.Equal => expr,
            // BinaryOp.NotEqual => expr,
            _ => throw new ArgumentOutOfRangeException()
        };
    }

    private BaroCall BaroCall(BuiltIn builtIn, BaroBinaryOp node) =>
        BuiltInCall(FindBuiltIn(builtIn), node.SourceSection, [], [
            node.Left,
            node.Right
        ]);

    private BaroBuiltInDefinition FindBuiltIn(BuiltIn b) =>
        prelude.GlobalDefinitions.OfType<BaroBuiltInDefinition>().First(d => d.Kind == b);
}