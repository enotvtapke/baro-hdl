using Compiler.Ir;

namespace Compiler.Lowerings;

public record BaroModuleEntry(
    BaroModule Module,
    Dictionary<string, GlobalSymbol> PublicGlobals,
    Dictionary<string, GlobalSymbol> PrivateGlobals
);