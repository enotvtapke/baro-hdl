namespace Compiler.Ir;

public interface IBaroExpression : IBaroNode;

public record BaroCall(IBaroExpression Callee, List<BaroCallArgument> Settings, List<BaroCallArgument> Arguments)
    : BaroNode, IBaroExpression;

public record BaroStringLiteral(string Value) : BaroNode, IBaroExpression;

public record BaroIntLiteral(long Value) : BaroNode, IBaroExpression;

public record BaroFloatLiteral(double Value) : BaroNode, IBaroExpression;

public record BaroNotConnectedLiteral : BaroNode, IBaroExpression;

public record BaroCallArgument(IBaroExpression Expression, BaroIdentifier? Name = null) : BaroNode;

// What a dot means is not knowable at parse time: `io.MAX` is a module-qualified name while
// `sensor.out` is a pin access. Name resolution rewrites the first kind into a BaroReference;
// whatever survives is a pin access, and the type checker resolves the pin against the
// component's type.
public record BaroMemberAccess(IBaroExpression Target, BaroIdentifier MemberName) : BaroNode, IBaroExpression;

public record BaroWireMerge(List<IBaroExpression> Wires) : BaroNode, IBaroExpression;

public record BaroReference(BaroIdentifier Name, Symbol? Symbol = null) : BaroNode, IBaroExpression;

public enum BinaryOp
{
    Add,
    Sub,
    Mul,
    Div,
    Mod,
    And,
    Or,
    Xor,
    Greater,
    GreaterEqual,
    Less,
    LessEqual,
    Equal,
    NotEqual,
}

public enum UnaryOp
{
    Not,
}

public record BaroBinaryOp(BinaryOp Op, IBaroExpression Left, IBaroExpression Right) : BaroNode, IBaroExpression;

public record BaroUnaryOp(UnaryOp Op, IBaroExpression Operand) : BaroNode, IBaroExpression;