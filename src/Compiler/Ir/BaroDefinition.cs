namespace Compiler.Ir;

public interface IBaroGlobalDefinition : IBaroNode
{
    Visibility Visibility { get; }
    BaroIdentifier Name { get; }
    Symbol? Symbol { get; }
};

public record BaroMacroDefinition(
    Visibility Visibility,
    BaroIdentifier Name,
    List<BaroParameter> Settings,
    List<BaroParameter> Parameters,
    BaroBlock Body,
    Symbol? Symbol = null
) : BaroNode, IBaroGlobalDefinition;

public record BaroParameter(BaroIdentifier Name, IBaroExpression? DefaultValue = null)
    : BaroNode;

public enum Visibility
{
    Public,
    Private
}

public record BaroBlock(List<BaroDefineVarStatement> Statements) : BaroNode;

public record BaroConstDefinition(Visibility Visibility, BaroIdentifier Name, IBaroExpression Value, Symbol? Symbol = null)
    : BaroNode, IBaroGlobalDefinition;