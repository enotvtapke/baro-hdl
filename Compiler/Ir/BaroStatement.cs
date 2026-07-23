namespace Compiler.Ir;

public record BaroDefineVarStatement(bool Output, BaroIdentifier Name, IBaroExpression Value)
    : BaroNode;

public record BaroInputDeclaration(BaroIdentifier Name) : BaroNode;