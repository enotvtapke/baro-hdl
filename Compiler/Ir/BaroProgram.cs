namespace Compiler.Ir;

public record BaroProgram(
    List<BaroImport> Imports,
    List<IBaroDefinition> Definitions,
    List<IBaroTopLevelStatement> TopLevelStatements
);

public record BaroImport(string Path, string? Alias);