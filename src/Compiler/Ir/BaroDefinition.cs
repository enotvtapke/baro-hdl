using Compiler.Lowerings.NameResolution;
using Compiler.Support;

namespace Compiler.Ir;

public interface IBaroDefinition : IBaroStatement
{
    Visibility Visibility { get; }
    BaroIdentifier Name { get; }
    DefinitionSymbol? Symbol { get; }
}

public interface IBaroCallableDefinition : IBaroDefinition
{
    List<BaroParameter> Settings { get; }
    List<BaroParameter> Parameters { get; }
}

public record BaroMacroDefinition(
    Visibility Visibility,
    BaroIdentifier Name,
    List<BaroParameter> Settings,
    List<BaroParameter> Parameters,
    BaroBlock Body
) : BaroNode, IBaroCallableDefinition
{
    // TODO Make symbol not nullable and throw exception when it is null. Or something similar
    public MacroSymbol? Symbol { get; init; }
    DefinitionSymbol? IBaroDefinition.Symbol => Symbol;
}

// TODO Use builtin enum
public record BaroBuiltInDefinition(
    BuiltIn Kind,
    List<BaroParameter> Settings,
    List<BaroParameter> Parameters,
    List<BaroIdentifier> Outputs
) : BaroNode, IBaroCallableDefinition
{
    public Visibility Visibility => Visibility.Public;
    public BaroIdentifier Name { get; } = new(Kind.ToString()) { SourceSection = Constants.SyntheticSourceSection };
    public BuiltInSymbol? Symbol { get; init; }
    DefinitionSymbol? IBaroDefinition.Symbol => Symbol;
}

public record BaroParameter(BaroIdentifier Name, IBaroExpression? DefaultValue = null) : BaroNode
{
    // TODO Add getter that return not nullable symbol and does null check
    public ParamSymbol? Symbol { get; init; }
}

public enum Visibility
{
    Public,
    Private
}

public record BaroConstDefinition(Visibility Visibility, BaroIdentifier Name, IBaroExpression Value)
    : BaroNode, IBaroDefinition
{
    public ConstSymbol? Symbol { get; init; }
    DefinitionSymbol? IBaroDefinition.Symbol => Symbol;
}
