
using Compiler.FileSystem;

namespace Compiler.Diagnostics;

public record SourceSection(
    int StartLine,
    int StartCol,
    int StartOffset,
    int EndOffset,
    SourceFile SourceFile
);

public record SourceFile(AbsolutePath Path, string Text);