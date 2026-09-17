namespace Compiler.Ir;

public interface IBaroStatement : IBaroNode;

public record BaroDefineVarStatement(bool Output, BaroIdentifier Name, IBaroExpression Value, VarSymbol? Symbol = null)
    : BaroNode, IBaroStatement;
