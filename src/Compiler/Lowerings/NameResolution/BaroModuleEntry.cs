using Compiler.Ir;

namespace Compiler.Lowerings.NameResolution;

public record BaroModuleEntry(
    BaroModule Module,
    Dictionary<string, GlobalSymbol> PublicGlobals,
    Dictionary<string, GlobalSymbol> PrivateGlobals
);