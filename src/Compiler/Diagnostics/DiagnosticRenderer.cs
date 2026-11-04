using Compiler.Support;

namespace Compiler.Diagnostics;

public static class DiagnosticRenderer
{
    public static string Render(Diagnostic diagnostic)
    {
        var span = diagnostic.Span;
        if (span == Constants.PreludeSourceSection) return "<prelude>";
        if (span == Constants.SyntheticSourceSection) return "<synthetic>";
        var line = span.SourceFile.Text.Split('\n')[span.StartLine - 1].TrimEnd('\r');
        var gutter = $"{span.StartLine} | ";
        var pad = new string(' ', gutter.Length + span.StartCol);
        var carets = new string('^', Math.Max(1, span.EndOffset - span.StartOffset + 1));

        return $"""
                {diagnostic.Severity}: {diagnostic.Message}
                At {span}
                {gutter}{line}
                {pad}{carets}
                """;
    }

    public static string RenderAll(DiagnosticsContainer diagnostics) =>
        string.Join("\n\n", diagnostics.Items.Select(Render));
}
