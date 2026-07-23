namespace Compiler.Diagnostics;

public record SourceSection(
    int StartLine,
    int StartCol,
    int StartOffset,
    int EndLine,
    int EndCol,
    int EndOffset,
    SourceFile SourceFile
);

public record SourceFile(string Path, string Text);