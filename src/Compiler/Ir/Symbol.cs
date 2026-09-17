using Compiler.Source;
using Compiler.Support;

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

public abstract class DeclaredSymbol : Symbol
{
    public abstract IBaroNode Owner { get; }
}

public abstract class GlobalSymbol : DeclaredSymbol
{
    public abstract override IBaroGlobalDefinition Owner { get; }

    public override string Name => Owner.Name.Name;
}

public class VarSymbol(BaroDefineVarStatement owner) : DeclaredSymbol
{
    private BaroDefineVarStatement _owner = owner;
    public override BaroDefineVarStatement Owner => _owner;
    public override string Name => Owner.Name.Name;

    public void Update(BaroDefineVarStatement owner) => _owner = owner;
}

public class MacroSymbol(BaroMacroDefinition owner) : GlobalSymbol
{
    private BaroMacroDefinition _owner = owner;
    public override BaroMacroDefinition Owner => _owner;

    public void Update(BaroMacroDefinition owner) => _owner = owner;
}

public class ConstSymbol(BaroConstDefinition owner) : GlobalSymbol
{
    private BaroConstDefinition _owner = owner;
    public override BaroConstDefinition Owner => _owner;

    public void Update(BaroConstDefinition owner) => _owner = owner;
}

public class ParamSymbol(BaroParameter owner) : DeclaredSymbol
{
    public override BaroParameter Owner { get; } = owner;
    public override string Name => Owner.Name.Name;
}

public class ImportAliasSymbol : DeclaredSymbol
{
    public ImportAliasSymbol(BaroImport import)
    {
        if (import.ResolvedPath is not { } resolvedPath)
            throw new BaroCompilationException($"Cannot generate symbol for unresolved import: {import}");
        if (import.Alias is null)
            throw new BaroCompilationException($"Cannot generate symbol for import without alias: {import}");

        Owner = import;
        Path = resolvedPath;
        Name = import.Alias.Name;
    }

    public override BaroImport Owner { get; }
    public AbsolutePath Path { get; }
    public override string Name { get; }
}

public class UnresolvedSymbol(string name) : Symbol
{
    public override string Name => name;
}
