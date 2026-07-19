namespace Compiler.Ir;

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

public record BaroIdentifier(string Name, BaroSourceSection SourceSection) : BaroNode, IBaroNode;