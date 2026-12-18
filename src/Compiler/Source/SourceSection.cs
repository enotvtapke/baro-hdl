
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
        ? $"<{SourceFile.Location}>"
        : $"{SourceFile.Location}:{StartLine}:{StartCol + 1}";
}

public record SourceFile(ModuleLocation Location, string Text);
