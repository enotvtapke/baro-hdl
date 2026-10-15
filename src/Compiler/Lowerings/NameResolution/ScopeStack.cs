using Compiler.Ir;
using Compiler.Support;

namespace Compiler.Lowerings.NameResolution;

public class ScopeStack
{
    public class Scope(Scope? parent)
    {
        public IReadOnlyDictionary<string, DeclaredSymbol> Definitions => _definitions;

        private readonly Dictionary<string, DeclaredSymbol> _definitions = new();
        public Scope? Parent => parent;

        public DeclaredSymbol? Lookup(string name) => _definitions.TryGetValue(name, out var s) ? s : parent?.Lookup(name);

        public DeclaredSymbol? LookupLocal(string name) => _definitions.GetValueOrDefault(name);

        public DeclaredSymbol? Define(DeclaredSymbol symbol)
        {
            var previousDefinition = _definitions.GetValueOrDefault(symbol.Name);
            _definitions[symbol.Name] = symbol;
            return previousDefinition;
        }
    }
    
    private Scope? _currentScope;

    public void EnterScope()
    {
        _currentScope = new Scope(_currentScope);
    }

    public Scope ExitScope()
    {
        if (_currentScope == null) throw new BaroCompilationException("Cannot exit top level scope");
        var prevScope = _currentScope;
        _currentScope = _currentScope.Parent;
        return prevScope;
    }
    
    public DeclaredSymbol? Define(DeclaredSymbol symbol)
    {
        if (_currentScope == null) throw new BaroCompilationException("Cannot declare name in top level scope");
        return _currentScope.Define(symbol);
    }

    public DeclaredSymbol? Lookup(string name) => _currentScope?.Lookup(name);

    public DeclaredSymbol? LookupLocal(string name) => _currentScope?.LookupLocal(name);
}