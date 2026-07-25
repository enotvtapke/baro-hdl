using Compiler.Diagnostics;

namespace Compiler.Ir;

public interface IBaroNode
{
    SourceSection SourceSection { get; }
}

public abstract record BaroNode : IBaroNode
{
    public required SourceSection SourceSection { get; init; }
}

public record BaroIdentifier(string Name) : BaroNode, IBaroNode;