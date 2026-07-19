namespace Compiler.Ir;

public interface IBaroStatement : IBaroNode;

public interface IBaroTopLevelStatement : IBaroNode;

public record BaroDefineVarStatement(bool Output, BaroIdentifier Name, IBaroExpression BaroExpression)
    : BaroNode, IBaroStatement, IBaroTopLevelStatement;

public record BaroInputDeclaration(BaroIdentifier Name) : BaroNode, IBaroTopLevelStatement;