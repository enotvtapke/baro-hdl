namespace Compiler.Ir;

public interface IBaroGlobalDefinition : IBaroNode
{
    Visibility Visibility { get; }
    BaroIdentifier Name { get; }
    GlobalSymbol? Symbol { get; }
}

public record BaroMacroDefinition(
    Visibility Visibility,
    BaroIdentifier Name,
    List<BaroParameter> Settings,
    List<BaroParameter> Parameters,
    BaroBlock Body
) : BaroNode, IBaroGlobalDefinition
{
    public MacroSymbol? Symbol { get; init; }
    GlobalSymbol? IBaroGlobalDefinition.Symbol => Symbol;
}

public record BaroParameter(BaroIdentifier Name, IBaroExpression? DefaultValue = null) : BaroNode
{
    public ParamSymbol? Symbol { get; init; }
}

public enum Visibility
{
    Public,
    Private
}

public record BaroBlock(List<IBaroStatement> Statements) : BaroNode;

public record BaroConstDefinition(Visibility Visibility, BaroIdentifier Name, IBaroExpression Value)
    : BaroNode, IBaroGlobalDefinition
{
    public ConstSymbol? Symbol { get; init; }
    GlobalSymbol? IBaroGlobalDefinition.Symbol => Symbol;
}
