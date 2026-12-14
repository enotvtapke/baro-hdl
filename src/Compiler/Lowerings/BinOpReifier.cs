using Compiler.Ir;
using Compiler.Lowerings.NameResolution;
using Compiler.Source;
using Compiler.Support;
using static Compiler.Support.IrBuilders;

namespace Compiler.Lowerings;

public class BinOpReifier(BaroModule prelude) : BaroTransformer
{
    public override BaroNode VisitBaroBinaryOp(BaroBinaryOp node)
    {
        var (left, right, at) = (node.Left, node.Right, node.SourceSection);
        return node.Op switch
        {
            BinaryOp.Add => Call(BuiltIn.Adder, at, left, right),
            BinaryOp.Sub => Call(BuiltIn.Subtract, at, left, right),
            BinaryOp.Mul => Call(BuiltIn.Multiply, at, left, right),
            BinaryOp.Div => Call(BuiltIn.Divide, at, left, right),
            BinaryOp.Mod => Call(BuiltIn.Modulo, at, left, right),
            BinaryOp.And => Call(BuiltIn.And, at, left, right),
            BinaryOp.Or => Call(BuiltIn.Or, at, left, right),
            BinaryOp.Xor => Call(BuiltIn.Xor, at, left, right),
            BinaryOp.Equal => Call(BuiltIn.Equals, at, left, right),
            BinaryOp.NotEqual => Not(Call(BuiltIn.Equals, at, left, right)),
            BinaryOp.Greater => Call(BuiltIn.Greater, at, left, right),
            BinaryOp.Less => Call(BuiltIn.Greater, at, right, left),
            BinaryOp.GreaterEqual => Not(Call(BuiltIn.Greater, at, right, left)),
            BinaryOp.LessEqual => Not(Call(BuiltIn.Greater, at, left, right)),
            _ => throw new BaroCompilationException($"Unknown binary operation '{node.Op}' to reify")
        };
    }

    private BaroCall Not(BaroCall condition) => Call(BuiltIn.Not, condition.SourceSection, condition);

    private BaroCall Call(BuiltIn builtIn, SourceSection at, params IBaroExpression[] arguments) =>
        BuiltInCall(Definition(builtIn), at, [], arguments);

    private BaroBuiltInDefinition Definition(BuiltIn builtIn) =>
        prelude.GlobalDefinitions.OfType<BaroBuiltInDefinition>().First(d => d.Kind == builtIn);
}
