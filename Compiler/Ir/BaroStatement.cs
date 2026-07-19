namespace Compiler.Ir;

public interface IBaroStatement : IBaroNode;

public interface IBaroTopLevelStatement : IBaroNode;

public record BaroDefineVarStatement(bool Output, string Name, IBaroExpression BaroExpression)
    : BaroNode, IBaroStatement, IBaroTopLevelStatement;

public record BaroInputDeclaration(string Name) : BaroNode, IBaroTopLevelStatement;