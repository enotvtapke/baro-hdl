
namespace Compiler.Source;

public record SourceSection(
    int StartLine,
    int StartCol,
    int StartOffset,
    int EndOffset,
    SourceFile SourceFile
)
{
    public override string ToString()
    {
        return $"{Path.GetFileName(SourceFile.Path.FileName)}:{StartLine}:{StartCol + 1}";
    }
};

public record SourceFile(AbsolutePath Path, string Text);