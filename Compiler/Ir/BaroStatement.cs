namespace Compiler.Ir;

public record BaroDefineVarStatement(bool Output, BaroIdentifier Name, IBaroExpression BaroExpression)
    : BaroNode;

public record BaroInputDeclaration(BaroIdentifier Name) : BaroNode;