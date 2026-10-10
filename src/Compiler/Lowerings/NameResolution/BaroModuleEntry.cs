using Compiler.Ir;

namespace Compiler.Lowerings.NameResolution;

public record BaroModuleEntry(
    BaroModule Module,
    Dictionary<string, DefinitionSymbol> PublicGlobals,
    Dictionary<string, DefinitionSymbol> PrivateGlobals
);