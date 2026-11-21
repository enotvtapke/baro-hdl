using Compiler.Ir;
using Compiler.Source;
using Compiler.Support;

namespace Compiler.Pipeline;

public sealed record CompilationUnit(SourceFile EntryFile, IReadOnlyDictionary<AbsolutePath, BaroModule> Modules)
{
    public CompilationUnit(SourceFile entryFile) : this(entryFile, new Dictionary<AbsolutePath, BaroModule>())
    {
    }

    public AbsolutePath EntryPath => EntryFile.Path;

    public BaroModule EntryModule => Modules[EntryPath];

    public BaroModule PreludeModule => Modules[Constants.PreludeSourceSection.SourceFile.Path];
}
