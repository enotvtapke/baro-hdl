namespace Compiler.Ir;

public interface IBaroStatement;

public interface IBaroTopLevelStatement;

public record BaroDefineVarStatement(bool Output, string Name, IBaroExpression BaroExpression)
    : IBaroStatement, IBaroTopLevelStatement;

public record BaroInputDeclaration(string Name) : IBaroTopLevelStatement;