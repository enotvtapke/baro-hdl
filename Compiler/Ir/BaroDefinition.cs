namespace Compiler.Ir;

public interface IBaroDefinition : IBaroNode;

public record BaroMacroDefinition(Visibility Visibility, string Name, List<string> Parameters, BaroBlock Body)
    : BaroNode, IBaroDefinition;

public enum Visibility
{
    Public,
    Private
}

public record BaroBlock(List<IBaroStatement> Statements) : BaroNode;

public record BaroConstDefinition(Visibility Visibility, string Name, IBaroExpression Value)
    : BaroNode, IBaroDefinition;