namespace Compiler.Ir;

public interface IBaroVarStatement : IBaroNode
{
    BaroIdentifier Name { get; }
    bool Output { get; }
}

public record BaroDefineVarStatement(bool Output, BaroIdentifier Name, IBaroExpression Value)
    : BaroNode, IBaroVarStatement;

public record BaroDeclareVarStatement(bool Output, BaroIdentifier Name, IBaroExpression? Value) 
    : BaroNode, IBaroVarStatement;