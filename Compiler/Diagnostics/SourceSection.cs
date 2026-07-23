namespace Compiler.Diagnostics;

public record SourceSection(
    int StartLine,
    int StartCol,
    int StartOffset,
    int EndOffset,
    SourceFile SourceFile
);

public record SourceFile(string Path, string Text);