namespace Compiler.Ir;

public interface IBaroExpression;

public record BaroMacroCall(string Name, List<BaroMacroCallArgument> Settings, List<BaroMacroCallArgument> Arguments)
    : IBaroExpression;

public record BaroStringLiteral(string Value) : IBaroExpression;

public record BaroIntegerLiteral(long Value) : IBaroExpression;

public record BaroFloatLiteral(double Value) : IBaroExpression;

public record BaroMacroCallArgument(string? Name, IBaroExpression Expression);

public record BaroPinAccess(IBaroExpression Component, string PinName) : IBaroExpression;

public record BaroWireMerge(List<IBaroExpression> Wires) : IBaroExpression;

public record BaroReference(string Name) : IBaroExpression;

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

public record BaroBinaryOp(BinaryOp Op, IBaroExpression Left, IBaroExpression Right) : IBaroExpression;

public record BaroUnaryOp(UnaryOp Op, IBaroExpression Operand) : IBaroExpression;