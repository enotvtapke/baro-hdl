namespace Compiler.Ir;

public interface IBaroDefinition;

public record BaroMacroDefinition(Visibility Visibility, string Name, List<String> Parameters, BaroBlock Body) : IBaroDefinition;

public enum Visibility { Public, Private }

public record BaroBlock(List<IBaroStatement> Statements);

public record BaroConstDefinition(Visibility Visibility, string Name, IBaroConstExpression Value) : IBaroDefinition;