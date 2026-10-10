namespace Compiler.Ir;

public interface IBaroStatement : IBaroNode;

public record BaroDefineVarStatement(BaroIdentifier Name, IBaroExpression Value) : BaroNode, IBaroStatement
{
    public VarSymbol? Symbol { get; init; }
}

// TODO this wrapper maybe should be removed and IBaroExpression should extend IBaroStatement just like with IBaroDefinition
public record BaroExprStatement(IBaroExpression Expr) : BaroNode, IBaroStatement;
