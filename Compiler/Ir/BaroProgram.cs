namespace Compiler.Ir;

public record BaroProgram(
    List<BaroImport> Imports,
    List<IBaroDefinition> Definitions,
    List<IBaroTopLevelStatement> TopLevelStatements
) : BaroNode;

public record BaroImport(string Path, string? Alias) : BaroNode;

public record BaroIdentifier(string Name, BaroSourceSection SourceSection) : BaroNode, IBaroNode;

public interface IBaroNode
{
    BaroSourceSection SourceSection { get; }
}

public abstract record BaroNode : IBaroNode
{
    public required BaroSourceSection SourceSection { get; init; }
}

public record BaroSourceSection(
    int StartLine,
    int StartCol,
    int StartOffset,
    int EndLine,
    int EndCol,
    int EndOffset,
    string Module
);