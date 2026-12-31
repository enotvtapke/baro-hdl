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
            BinaryOp.Equal => Comparison(BuiltIn.Equals, at, left, right),
            BinaryOp.NotEqual => Comparison(BuiltIn.Equals, at, left, right, negated: true),
            BinaryOp.Greater => Comparison(BuiltIn.Greater, at, left, right),
            BinaryOp.Less => Comparison(BuiltIn.Greater, at, right, left),
            BinaryOp.GreaterEqual => Comparison(BuiltIn.Greater, at, right, left, negated: true),
            BinaryOp.LessEqual => Comparison(BuiltIn.Greater, at, left, right, negated: true),
            _ => throw new BaroCompilationException($"Unknown binary operation '{node.Op}' to reify")
        };
    }

    public override BaroNode VisitBaroUnaryOp(BaroUnaryOp node)
    {
        var (operand, at) = (node.Operand, node.SourceSection);
        return node.Op switch
        {
            UnaryOp.Not => Call(BuiltIn.Not, at, operand),
            UnaryOp.Minus => Call(BuiltIn.Subtract, at, new BaroIntLiteral(0) { SourceSection = at }, operand),
            UnaryOp.Plus => (BaroNode)operand,
            _ => throw new BaroCompilationException($"Unknown unary operation '{node.Op}' to reify")
        };
    }

    private BaroCall Comparison(
        BuiltIn comparison, SourceSection at, IBaroExpression first, IBaroExpression second, bool negated = false
    )
    {
        var (fixedFirst, fixedSecond) = (StaticValue(first), StaticValue(second));
        if (!negated && fixedFirst is null && fixedSecond is null) return Call(comparison, at, first, second);

        var definition = Definition(comparison);
        var settings = definition.Settings.Select(setting => setting.Name.Name switch
        {
            "Output" when negated => new BaroStringLiteral("0") { SourceSection = at },
            "FalseOutput" when negated => new BaroStringLiteral("1") { SourceSection = at },
            "Value1" when fixedFirst is not null => fixedFirst,
            "Value2" when fixedSecond is not null => fixedSecond,
            _ => setting.DefaultValue!
        });
        return BuiltInCall(definition, at, settings.ToArray(), [
            fixedFirst is null ? first : NotConnected(at),
            fixedSecond is null ? second : NotConnected(at)
        ]);
    }

    private static IBaroExpression? StaticValue(IBaroExpression operand) =>
        operand switch
        {
            BaroBoolLiteral literal => LiteralsReifier.ToStringLiteral(literal),
            BaroStringLiteral { Value: "" } => null, // We cannot provide empty string as setting because game interprets it as no value and not ""
            IBaroStaticLiteral => operand,
            _ => null
        };

    private static BaroNotConnectedLiteral NotConnected(SourceSection at) => new() { SourceSection = at };

    private BaroCall Call(BuiltIn builtIn, SourceSection at, params IBaroExpression[] arguments) =>
        BuiltInCall(Definition(builtIn), at, [], arguments);

    private BaroBuiltInDefinition Definition(BuiltIn builtIn) =>
        prelude.GlobalDefinitions.OfType<BaroBuiltInDefinition>().First(d => d.Kind == builtIn);
}
