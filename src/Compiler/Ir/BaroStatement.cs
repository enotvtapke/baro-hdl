namespace Compiler.Ir;

public record BaroDefineVarStatement(bool Output, BaroIdentifier Name, IBaroExpression Value)
    : BaroNode;
