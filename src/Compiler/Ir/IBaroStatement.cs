namespace Compiler.Ir;

public interface IBaroStatement : IBaroNode;

public record BaroDefineVarStatement(bool Output, BaroIdentifier Name, IBaroExpression Value) : BaroNode, IBaroStatement
{
    public VarSymbol? Symbol { get; init; }
}