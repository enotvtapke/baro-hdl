
namespace Compiler.Source;

public record SourceSection(
    int StartLine,
    int StartCol,
    int StartOffset,
    int EndOffset,
    SourceModule SourceModule
)
{
    public bool IsSynthetic => StartLine < 1;
    
    public override string ToString() => IsSynthetic
        ? $"<{SourceModule.Location}>"
        : $"{SourceModule.Location}:{StartLine}:{StartCol + 1}";
}

public record SourceModule(ModuleLocation Location, string Text);
