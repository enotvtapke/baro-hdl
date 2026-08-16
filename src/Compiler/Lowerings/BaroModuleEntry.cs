using Compiler.Ir;

namespace Compiler.Lowerings;

public record BaroModuleEntry(
    BaroModule module,
    Dictionary<string, GlobalSymbol> publicGlobals,
    Dictionary<string, GlobalSymbol> privateGlobals
);