using Compiler.Ir;
using Compiler.Support;

namespace Compiler.Lowerings;

public class ScopeStack
{
    private class Scope
    {
        private readonly Dictionary<string, Symbol> _definitions = new();
        public Scope? Parent;

        public Symbol? Lookup(string name) => _definitions.TryGetValue(name, out var s) ? s : Parent?.Lookup(name);

        public void Define(Symbol symbol) => _definitions[symbol.Name] = symbol;
    }
    
    private Scope? _currentScope;

    public void EnterScope()
    {
        _currentScope = new Scope
        {
            Parent = _currentScope
        };
    }

    public void ExitScope()
    {
        if (_currentScope == null) throw new BaroCompilationException("Cannot exit top level scope");
        _currentScope = _currentScope.Parent;
    }
    
    public void Define(Symbol symbol)
    {
        if (_currentScope == null) throw new BaroCompilationException("Cannot declare name in top level scope");
        _currentScope.Define(symbol);
    }

    public Symbol? Lookup(string name) => _currentScope?.Lookup(name);
}