using Compiler.Source;

namespace Compiler.Diagnostics;

public enum Severity { Error, Warning }

public record Diagnostic(Severity Severity, string Message, SourceSection Span);

public sealed class DiagnosticsContainer
{
    private readonly List<Diagnostic> _items = [];
    public IReadOnlyList<Diagnostic> Items => _items;
    public bool HasErrors => _items.Any(d => d.Severity == Severity.Error);
    // Use IBaroNode to not write node.SourceSection all the time
    public void Error(SourceSection span, string msg)   => _items.Add(new(Severity.Error, msg, span));
    public void Warning(SourceSection span, string msg) => _items.Add(new(Severity.Warning, msg, span));
}
