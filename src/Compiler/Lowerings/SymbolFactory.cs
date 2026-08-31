using Compiler.Ir;

namespace Compiler.Lowerings;

public class SymbolFactory(long firstSymbolId = 0)
{
    private long _nextSymbolId = firstSymbolId;

    public ConstSymbol SymbolFor(BaroConstDefinition definition)
    {
        return new ConstSymbol(definition) { Id = _nextSymbolId++ };
    }

    public ImportAliasSymbol SymbolFor(BaroImport definition)
    {
        return new ImportAliasSymbol(definition) { Id = _nextSymbolId++ };
    }

    public MacroSymbol SymbolFor(BaroMacroDefinition definition)
    {
        return new MacroSymbol(definition) { Id = _nextSymbolId++ };
    }

    public UnresolvedSymbol UnresolvedSymbol()
    {
        return new UnresolvedSymbol { Id = _nextSymbolId++ };
    }

    public VarSymbol SymbolFor(BaroDefineVarStatement definition)
    {
        return new VarSymbol(definition) { Id = _nextSymbolId++ };
    }

    public ParamSymbol SymbolFor(BaroParameter declaration)
    {
        return new ParamSymbol(declaration) { Id = _nextSymbolId++ };
    }

    public GlobalSymbol SymbolFor(IBaroGlobalDefinition definition)
    {
        return definition switch
        {
            BaroConstDefinition baroConstDefinition => SymbolFor(baroConstDefinition),
            BaroMacroDefinition baroMacroDefinition => SymbolFor(baroMacroDefinition),
            _ => throw new ArgumentOutOfRangeException(nameof(definition))
        };
    }
}