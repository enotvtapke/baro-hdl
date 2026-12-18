namespace Compiler.Pipeline;

public sealed record CompilerLimits
{
    public const int DefaultRecursionLimit = 128;
    public const int DefaultExpansionLimit = 100_000;

    public int RecursionLimit { get; init; } = DefaultRecursionLimit;
    public int ExpansionLimit { get; init; } = DefaultExpansionLimit;
}
