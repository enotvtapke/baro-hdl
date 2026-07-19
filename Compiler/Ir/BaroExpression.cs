namespace Compiler.Ir;

public interface IBaroExpression;

public record BaroMacroCall(string Name, List<BaroMacroCallSetting> Settings, List<BaroMacroCallArgument> Arguments)
    : IBaroExpression;

public interface IBaroConstExpression : IBaroExpression;

public record BaroStringExpression(string Value) : IBaroConstExpression;

public record BaroIntegerExpression(long Value) : IBaroConstExpression;

public record BaroFloatExpression(double Value) : IBaroConstExpression;

public record BaroConstReference(string Name) : IBaroConstExpression;

public record BaroMacroCallArgument(string? Name, IBaroExpression Expression);

public record BaroMacroCallSetting(string? Name, IBaroConstExpression Expression);

public record BaroPinAccess(IBaroExpression Component, string PinName) : IBaroExpression;

public record BaroWireMerge(List<IBaroExpression> Wires) : IBaroExpression;

public record BaroVarReference(string Name) : IBaroExpression;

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
    Equals,
}

public enum UnaryOp
{
    Not,
}

public record BaroBinaryOp(BinaryOp Op, IBaroExpression Left, IBaroExpression Right) : IBaroExpression;

public record BaroUnaryOp(UnaryOp Op, IBaroExpression Operand) : IBaroExpression;