using Compiler.Ir;

namespace Compiler.Lowerings;

public static class SymbolFactory
{
    private static long _nextSymbolId = 0;
    
    public static ConstSymbol SymbolFor(BaroConstDefinition definition)
    {
        return new ConstSymbol(definition) { Id = _nextSymbolId++ };
    }
    
    public static MacroSymbol SymbolFor(BaroMacroDefinition definition)
    {
        return new MacroSymbol(definition) { Id = _nextSymbolId++ };
    }
    
    public static UnresolvedSymbol UnresolvedSymbol()
    {
        return new UnresolvedSymbol { Id = _nextSymbolId++ };
    }

    public static VarSymbol SymbolFor(BaroDefineVarStatement definition)
    {
        return new VarSymbol(definition) { Id = _nextSymbolId++ };
    }
    
    public static InputSymbol SymbolFor(BaroInputDeclaration declaration)
    {
        return new InputSymbol(declaration) { Id = _nextSymbolId++ };
    }
    
    public static ParamSymbol SymbolFor(BaroParameter declaration)
    {
        return new ParamSymbol(declaration) { Id = _nextSymbolId++ };
    }
    
    public static Symbol SymbolFor(List<IBaroGlobalDefinition> definitions)
    {
        return new OverloadedSymbol([.. definitions.Select(SymbolFor)]) { Id = _nextSymbolId++ };
    }
    
    public static GlobalSymbol SymbolFor(IBaroGlobalDefinition definition)
    {
        return definition switch
        {
            BaroConstDefinition baroConstDefinition => SymbolFor(baroConstDefinition),
            BaroMacroDefinition baroMacroDefinition => SymbolFor(baroMacroDefinition),
            _ => throw new ArgumentOutOfRangeException(nameof(definition))
        };
    }
}