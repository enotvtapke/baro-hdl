using Compiler.Diagnostics;
using Compiler.Source;

namespace Compiler.Ir;

public interface IBaroNode
{
    SourceSection SourceSection { get; }
}

public abstract record BaroNode : IBaroNode
{
    public required SourceSection SourceSection { get; init; }
}

public record BaroIdentifier(string Name) : BaroNode
{
    public override string ToString() => $"'{Name}'";
}