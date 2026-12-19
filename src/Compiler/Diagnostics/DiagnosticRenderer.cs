using Compiler.Support;

namespace Compiler.Diagnostics;

public static class DiagnosticRenderer
{
    public static string Render(Diagnostic diagnostic)
    {
        var span = diagnostic.Span;
        var header = $"""
                      {diagnostic.Severity}: {diagnostic.Message}
                      At {span}
                      """;
        if (span.IsSynthetic) return header;

        var line = span.SourceModule.Text.Split('\n')[span.StartLine - 1].TrimEnd('\r');
        var gutter = $"{span.StartLine} | ";
        var pad = new string(' ', gutter.Length + span.StartCol);
        var spanLength = span.EndOffset - span.StartOffset + 1;
        var carets = new string('^', Math.Max(1, Math.Min(spanLength, line.Length - span.StartCol)));

        return $"""
                {header}
                {gutter}{line}
                {pad}{carets}
                """;
    }

    public static string RenderAll(DiagnosticsContainer diagnostics) =>
        string.Join("\n\n", diagnostics.Items.Select(Render));
}
