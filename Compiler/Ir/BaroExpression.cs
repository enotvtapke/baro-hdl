namespace Compiler.Ir;

public interface IBaroExpression : IBaroNode;

public record BaroMacroCall(string Name, List<BaroMacroCallArgument> Settings, List<BaroMacroCallArgument> Arguments)
    : BaroNode, IBaroExpression;

public record BaroStringLiteral(string Value) : BaroNode, IBaroExpression;

public record BaroIntegerLiteral(long Value) : BaroNode, IBaroExpression;

public record BaroFloatLiteral(double Value) : BaroNode, IBaroExpression;

public record BaroMacroCallArgument(string? Name, IBaroExpression Expression) : BaroNode;

public record BaroPinAccess(IBaroExpression Component, string PinName) : BaroNode, IBaroExpression;

public record BaroWireMerge(List<IBaroExpression> Wires) : BaroNode, IBaroExpression;

public record BaroReference(string Name) : BaroNode, IBaroExpression;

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