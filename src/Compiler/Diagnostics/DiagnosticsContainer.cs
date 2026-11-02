using Compiler.Ir;
using Compiler.Source;

namespace Compiler.Diagnostics;

public enum Severity
{
    Error,
    Warning
}

public record Diagnostic(Severity Severity, SourceSection Span, string Message);

public sealed class DiagnosticsContainer(Action<Diagnostic>? onDiagnostic = null)
{
    private readonly List<Diagnostic> _items = [];
    public IReadOnlyList<Diagnostic> Items => _items;
    public bool HasErrors => _items.Any(d => d.Severity == Severity.Error);
    public bool HasWarnings => _items.Any(d => d.Severity == Severity.Warning);
    public IReadOnlyList<Diagnostic> Errors => _items.FindAll(d => d.Severity == Severity.Error);
    public IReadOnlyList<Diagnostic> Warnings => _items.FindAll(d => d.Severity == Severity.Warning);

    public Diagnostic Error(SourceSection span, string msg) => Add(Severity.Error, span, msg);

    public Diagnostic Error(IBaroNode node, string msg) => Error(node.SourceSection, msg);

    public Diagnostic Warning(SourceSection span, string msg) => Add(Severity.Warning, span, msg);

    public Diagnostic Warning(IBaroNode node, string msg) => Warning(node.SourceSection, msg);

    private Diagnostic Add(Severity severity, SourceSection span, string msg)
    {
        var diagnostic = new Diagnostic(severity, span, msg);
        _items.Add(diagnostic);
        onDiagnostic?.Invoke(diagnostic);
        return diagnostic;
    }
}