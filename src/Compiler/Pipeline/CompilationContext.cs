using Compiler.Diagnostics;
using Compiler.Lowerings.NameResolution;
using Compiler.Source;

namespace Compiler.Pipeline;

public sealed record CompilationContext(
    DiagnosticsContainer Diagnostics,
    SourceManager Sources,
    SymbolFactory Symbols
)
{
    public const int DefaultRecursionLimit = 128;

    public int RecursionLimit { get; init; } = DefaultRecursionLimit;
}
