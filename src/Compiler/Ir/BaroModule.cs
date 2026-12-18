using Compiler.Source;

namespace Compiler.Ir;

public record BaroModule(
    List<BaroImport> Imports,
    List<IBaroDefinition> GlobalDefinitions,
    BaroMacroDefinition Main
) : BaroNode;

public record BaroImport(string Path, BaroIdentifier? Alias = null, ModuleLocation? ResolvedLocation = null) : BaroNode;