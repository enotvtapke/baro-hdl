using Compiler.Ir;
using Compiler.Support;

namespace Compiler.Lowerings.PartialEvaluation;

public class EvaluationEnvironment
{
    // TODO merge with name resolution scope
    public class Scope(Scope? parent)
    {
        public IReadOnlyDictionary<long, IValue> Definitions => _definitions;

        private readonly Dictionary<long, IValue> _definitions = new();
        public Scope? Parent => parent;

        public IValue? Lookup(Symbol symbol) => _definitions.TryGetValue(symbol.Id, out var s) ? s : parent?.Lookup(symbol);

        public IValue? LookupLocal(Symbol symbol) => _definitions.GetValueOrDefault(symbol.Id);

        public IValue? Define(Symbol symbol, IValue value)
        {
            var previousDefinition = _definitions.GetValueOrDefault(symbol.Id);
            _definitions[symbol.Id] = value;
            return previousDefinition;
        }
    }

    public EvaluationEnvironment()
    {
        EnterScope();
    }
    
    public Scope? CurrentScope;

    public T InScope<T>(Scope? scope, Func<T> action)
    {
        var saved = CurrentScope;
        CurrentScope = scope;
        var res = action();
        CurrentScope = saved;
        return res;
    }

    public void EnterScope()
    {
        CurrentScope = new Scope(CurrentScope);
    }

    public Scope ExitScope()
    {
        if (CurrentScope == null) throw new BaroCompilationException("Cannot exit top level scope");
        var prevScope = CurrentScope;
        CurrentScope = CurrentScope.Parent;
        return prevScope;
    }
    
    public IValue? Define(Symbol symbol, IValue value)
    {
        if (CurrentScope == null) throw new BaroCompilationException("Cannot declare name in top level scope");
        return CurrentScope.Define(symbol, value);
    }

    public IValue? Lookup(Symbol symbol) => CurrentScope?.Lookup(symbol);

    public IValue? LookupLocal(Symbol symbol) => CurrentScope?.LookupLocal(symbol);
}
