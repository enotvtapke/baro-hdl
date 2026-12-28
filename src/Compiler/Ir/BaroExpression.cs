using Compiler.Diagnostics;
using static Compiler.Ir.BaroStructLiteral;

namespace Compiler.Ir;

public interface IBaroExpression : IBaroNode;

public record BaroBlock(List<IBaroStatement> Statements, IBaroExpression Expression) : BaroNode, IBaroExpression;

public record BaroCall(IBaroExpression Callee, List<BaroCallArgument> Settings, List<BaroCallArgument> Arguments)
    : BaroNode, IBaroExpression;

public interface IBaroLiteral : IBaroExpression;

public interface IBaroStaticLiteral : IBaroLiteral; // TODO look where this type can be used

public record BaroStringLiteral(string Value) : BaroNode, IBaroStaticLiteral;

public record BaroIntLiteral(long Value) : BaroNode, IBaroStaticLiteral;

public record BaroFloatLiteral(double Value) : BaroNode, IBaroStaticLiteral;

public record BaroBoolLiteral(bool Value) : BaroNode, IBaroStaticLiteral;

public record BaroStructLiteral(List<BaroStructLiteralField> Fields) : BaroNode, IBaroLiteral
{
    public record BaroStructLiteralField(BaroIdentifier Name, IBaroExpression Value);
}

public record BaroLambdaLiteral(BaroMacroDefinition Macro) : BaroNode, IBaroLiteral;

public record BaroNotConnectedLiteral : BaroNode, IBaroLiteral;

public record BaroErrorExpression(Diagnostic Cause) : BaroNode, IBaroExpression;

public record BaroCallArgument(IBaroExpression Expression, BaroIdentifier? Name = null) : BaroNode;

public record BaroMemberAccess(IBaroExpression Target, BaroIdentifier MemberName) : BaroNode, IBaroExpression;

public record BaroWireMerge(List<IBaroExpression> Wires) : BaroNode, IBaroExpression;

public record BaroReference(BaroIdentifier Name) : BaroNode, IBaroExpression
{
    // TODO I am tired of checking for not null after name resolution. Can it be fixed?
    public Symbol? Symbol { get; init; }
}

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
    Minus,
    Plus
}

public record BaroBinaryOp(BinaryOp Op, IBaroExpression Left, IBaroExpression Right) : BaroNode, IBaroExpression;

public record BaroUnaryOp(UnaryOp Op, IBaroExpression Operand) : BaroNode, IBaroExpression;