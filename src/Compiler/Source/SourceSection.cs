
namespace Compiler.Source;

public record SourceSection(
    int StartLine,
    int StartCol,
    int StartOffset,
    int EndOffset,
    SourceFile SourceFile
)
{
    public bool IsSynthetic => StartLine < 1;
    
    public override string ToString() => IsSynthetic
        ? $"<{SourceFile.Path.FileName}>"
        : $"{SourceFile.Path.FileName}:{StartLine}:{StartCol + 1}";
}

public record SourceFile(AbsolutePath Path, string Text);
