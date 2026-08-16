using Compiler.Source;

namespace Compiler.Ir;

public abstract class Symbol
{
    public required long Id { get; init; }
    public abstract string Name { get; }

    public override int GetHashCode()
    {
        return Id.GetHashCode();
    }

    protected bool Equals(Symbol other)
    {
        return Id == other.Id;
    }

    public override bool Equals(object? obj)
    {
        if (obj is null) return false;
        if (ReferenceEquals(this, obj)) return true;
        if (obj.GetType() != GetType()) return false;
        return Equals((Symbol)obj);
    }
}

public abstract class GlobalSymbol : Symbol
{
    public abstract IBaroGlobalDefinition Definition { get; }

    public override string Name => Definition.Name.Name;
};

// Declaration back-pointers are a snapshot of the IR as it was when the symbol was created. They
// are safe to read for anything rewrite-stable - the name, the visibility, the source section -
// but a pass that rewrites declarations invalidates the node itself.
public class VarSymbol(BaroDefineVarStatement declaration) : Symbol
{
    public BaroDefineVarStatement Declaration { get; } = declaration;
    public override string Name => Declaration.Name.Name;
}

public class MacroSymbol(BaroMacroDefinition definition) : GlobalSymbol
{
    public override BaroMacroDefinition Definition { get; } = definition;
    public override string Name => Definition.Name.Name;
}

public class ParamSymbol(BaroParameter declaration) : Symbol
{
    public BaroParameter Declaration { get; } = declaration;
    public override string Name => Declaration.Name.Name;
}

public class ConstSymbol(BaroConstDefinition definition) : GlobalSymbol
{
    public override BaroConstDefinition Definition { get; } = definition;
    public override string Name => Definition.Name.Name;
}

public class InputSymbol(BaroInputDeclaration declaration) : Symbol
{
    public BaroInputDeclaration Declaration { get; } = declaration;
    public override string Name => Declaration.Name.Name;
}

// An import alias denotes a module rather than a value, which is what lets `.` dispatch on
// the kind of symbol its left side resolves to instead of on a syntactic special case.
public class ModuleSymbol(AbsolutePath path, string alias) : Symbol
{
    public AbsolutePath Path { get; } = path;
    public override string Name => alias;
}

public class UnresolvedSymbol : Symbol
{
    public override string Name => "_unresolved";
}

public sealed class OverloadedSymbol(params List<Symbol> symbols) : Symbol
{
    public override string Name => symbols[0].Name;
    public IReadOnlyList<Symbol> Overloads => symbols;

    public void Add(Symbol overload) => symbols.Add(overload);
}
