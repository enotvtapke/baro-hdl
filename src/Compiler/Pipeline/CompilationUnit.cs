using Compiler.Ir;
using Compiler.Source;
using Compiler.Support;

namespace Compiler.Pipeline;

public sealed record CompilationUnit(SourceModule Entry, IReadOnlyDictionary<ModuleLocation, BaroModule> Modules)
{
    public CompilationUnit(SourceModule entry) : this(entry, new Dictionary<ModuleLocation, BaroModule>())
    {
    }

    public ModuleLocation EntryLocation => Entry.Location;

    public BaroModule EntryModule => Modules[EntryLocation];

    public BaroModule PreludeModule => Modules[Constants.PreludeSourceSection.SourceModule.Location];
}
