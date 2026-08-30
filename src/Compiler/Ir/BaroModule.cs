using Compiler.Source;

namespace Compiler.Ir;

public record BaroModule(
    List<BaroImport> Imports,
    List<IBaroGlobalDefinition> Definitions,
    BaroMacroDefinition Main
) : BaroNode;

public record BaroImport(string Path, BaroIdentifier? Alias = null, AbsolutePath? ResolvedPath = null) : BaroNode;