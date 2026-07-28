namespace Compiler.Ir;

public interface IBaroDefinition : IBaroNode;

public record BaroMacroDefinition(
    Visibility Visibility,
    BaroIdentifier Name,
    List<BaroParameter> Settings,
    List<BaroParameter> Parameters,
    BaroBlock Body
) : BaroNode, IBaroDefinition;

public record BaroParameter(BaroIdentifier Name, IBaroExpression? DefaultValue = null)
    : BaroNode;

public enum Visibility
{
    Public,
    Private
}

public record BaroBlock(List<BaroDefineVarStatement> Statements) : BaroNode;

public record BaroConstDefinition(Visibility Visibility, BaroIdentifier Name, IBaroExpression Value)
    : BaroNode, IBaroDefinition;