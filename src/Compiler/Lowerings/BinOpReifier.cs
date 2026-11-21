using Compiler.Ir;
using Compiler.Lowerings.NameResolution;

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

    private BaroCall BaroCall(BuiltIn builtIn, BaroBinaryOp node)
    {
        var baroBuiltInDefinition = FindBuiltIn(builtIn);
        return new BaroCall(
            new BaroReference(baroBuiltInDefinition.Name with { })
                { Symbol = baroBuiltInDefinition.Symbol, SourceSection = node.SourceSection }, [], [
                new BaroCallArgument(node.Left)
                {
                    SourceSection = node.Left.SourceSection,
                },
                new BaroCallArgument(node.Right) { SourceSection = node.Right.SourceSection }
            ]) { SourceSection = node.SourceSection};
    }

    BaroBuiltInDefinition FindBuiltIn(BuiltIn b)
    {
        return prelude.GlobalDefinitions.OfType<BaroBuiltInDefinition>()
            .First(d => d.Kind == b);
    }
}