namespace Compiler.Ir;

public record BaroProgram(
    List<BaroImport> Imports,
    List<IBaroDefinition> Definitions,
    List<IBaroTopLevelStatement> TopLevelStatements
) : BaroNode;

public record BaroImport(string Path, string? Alias) : BaroNode;

public record BaroIdentifier(string Name, BaroSourceSection SourceSection) : BaroNode, IBaroNode;