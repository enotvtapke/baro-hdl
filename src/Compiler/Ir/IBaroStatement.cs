namespace Compiler.Ir;

public interface IBaroStatement : IBaroNode;

public record BaroDefineVarStatement(BaroIdentifier Name, IBaroExpression Value) : BaroNode, IBaroStatement
{
    public VarSymbol? Symbol { get; init; }
}