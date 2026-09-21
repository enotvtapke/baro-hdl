using Compiler.Ir;

namespace Compiler.Lowerings.NameResolution;

public class SymbolFactory(long firstSymbolId = 0)
{
    private long _nextSymbolId = firstSymbolId;

    public BaroConstDefinition Bind(BaroConstDefinition definition)
    {
        var symbol = new ConstSymbol(definition) { Id = _nextSymbolId++ };
        var bound = definition with { Symbol = symbol };
        symbol.Update(bound);
        return bound;
    }

    public BaroMacroDefinition Bind(BaroMacroDefinition definition)
    {
        var symbol = new MacroSymbol(definition) { Id = _nextSymbolId++ };
        var bound = definition with { Symbol = symbol };
        symbol.Update(bound);
        return bound;
    }
    
    public BaroBuiltInDefinition Bind(BaroBuiltInDefinition definition)
    {
        var symbol = new BuiltInSymbol(definition) { Id = _nextSymbolId++ };
        var bound = definition with { Symbol = symbol };
        symbol.Update(bound);
        return bound;
    }
    
    public BaroDefineVarStatement Bind(BaroDefineVarStatement definition)
    {
        var symbol = SymbolFor(definition);
        var bound = definition with { Symbol = symbol };
        symbol.Update(bound);
        return bound;
    }

    public BaroParameter Bind(BaroParameter declaration)
    {
        var symbol = SymbolFor(declaration);
        var bound = declaration with { Symbol = symbol };
        symbol.Update(bound);
        return bound;
    }

    public IBaroGlobalDefinition Bind(IBaroGlobalDefinition definition)
    {
        return definition switch
        {
            BaroConstDefinition baroConstDefinition => Bind(baroConstDefinition),
            BaroMacroDefinition baroMacroDefinition => Bind(baroMacroDefinition),
            BaroBuiltInDefinition baroBuiltInDefinition => Bind(baroBuiltInDefinition),
            _ => throw new ArgumentOutOfRangeException(nameof(definition))
        };
    }

    public ImportAliasSymbol SymbolFor(BaroImport definition)
    {
        return new ImportAliasSymbol(definition) { Id = _nextSymbolId++ };
    }

    public UnresolvedSymbol UnresolvedSymbol(string name)
    {
        return new UnresolvedSymbol(name) { Id = _nextSymbolId++ };
    }
    
    public VarSymbol SymbolFor(BaroDefineVarStatement definition)
    {
        return new VarSymbol(definition) { Id = _nextSymbolId++ };
    }

    public ParamSymbol SymbolFor(BaroParameter declaration)
    {
        return new ParamSymbol(declaration) { Id = _nextSymbolId++ };
    }
}
