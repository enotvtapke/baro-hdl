using Compiler.Ir;
using Compiler.Support;

namespace Compiler.Lowerings.NameResolution;

public class ScopeStack
{
    public class Scope(Scope? parent)
    {
        public IReadOnlyDictionary<string, Symbol> Definitions => _definitions;

        private readonly Dictionary<string, Symbol> _definitions = new();
        public Scope? Parent => parent;

        public Symbol? Lookup(string name) => _definitions.TryGetValue(name, out var s) ? s : parent?.Lookup(name);

        public Symbol? LookupLocal(string name) => _definitions.GetValueOrDefault(name);

        public Symbol? Define(Symbol symbol)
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
    
    public Symbol? Define(Symbol symbol)
    {
        if (_currentScope == null) throw new BaroCompilationException("Cannot declare name in top level scope");
        return _currentScope.Define(symbol);
    }

    public Symbol? Lookup(string name) => _currentScope?.Lookup(name);

    public Symbol? LookupLocal(string name) => _currentScope?.LookupLocal(name);
}