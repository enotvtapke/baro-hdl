namespace Compiler.Ir;

public record BaroModule(
    List<BaroImport> Imports,
    List<IBaroDefinition> Definitions,
    List<IBaroTopLevelStatement> TopLevelStatements
) : BaroNode;

public record BaroImport(string Path, string? Alias = null) : BaroNode;