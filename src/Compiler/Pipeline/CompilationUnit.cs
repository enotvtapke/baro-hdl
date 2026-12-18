using Compiler.Ir;
using Compiler.Source;
using Compiler.Support;

namespace Compiler.Pipeline;

public sealed record CompilationUnit(SourceFile EntryFile, IReadOnlyDictionary<ModuleLocation, BaroModule> Modules)
{
    public CompilationUnit(SourceFile entryFile) : this(entryFile, new Dictionary<ModuleLocation, BaroModule>())
    {
    }

    public ModuleLocation EntryLocation => EntryFile.Location;

    public BaroModule EntryModule => Modules[EntryLocation];

    public BaroModule PreludeModule => Modules[Constants.PreludeSourceSection.SourceFile.Location];
}
