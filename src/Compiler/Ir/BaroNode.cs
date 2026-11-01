using System.Runtime.CompilerServices;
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

    public override int GetHashCode()
    {
        return RuntimeHelpers.GetHashCode(this);
    }

    public virtual bool Equals(BaroNode? other)
    {
        return ReferenceEquals(this, other);
    }
}

public record BaroIdentifier(string Name) : BaroNode
{
    public override string ToString() => $"'{Name}'";
}