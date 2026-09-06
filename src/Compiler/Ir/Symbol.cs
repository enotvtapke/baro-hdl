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

public abstract class GlobalSymbol : Symbol
{
    public abstract IBaroGlobalDefinition Definition { get; }

    public override string Name => Definition.Name.Name;
};

public class VarSymbol : Symbol
{
    private IBaroVarStatement? _definition;

    public VarSymbol(BaroDefineVarStatement definition)
    {
        Name = definition.Name.Name;
        Output = definition.Output;
        DeclarationSection = definition.SourceSection;
        Declared = false;
        _definition = definition;
    }

    public VarSymbol(BaroDeclareVarStatement declaration)
    {
        Name = declaration.Name.Name;
        Output = declaration.Output;
        DeclarationSection = declaration.SourceSection;
        Declared = true;
        _definition = declaration.Value is null ? null : declaration;
    }

    public override string Name { get; }
    public bool Output { get; }
    public bool Declared { get; }
    public SourceSection DeclarationSection { get; }

    public IBaroVarStatement? Definition => _definition;
    public bool IsDriven => _definition is not null;

    public void Update(IBaroVarStatement definition) => _definition = definition;
}

public class MacroSymbol(BaroMacroDefinition definition) : GlobalSymbol
{
    private BaroMacroDefinition _definition = definition;
    public override BaroMacroDefinition Definition => _definition;

    public void Update(BaroMacroDefinition definition) => _definition = definition;
}

public class ParamSymbol(BaroParameter declaration) : Symbol
{
    public BaroParameter Declaration { get; } = declaration;
    public override string Name => Declaration.Name.Name;
}

public class ConstSymbol(BaroConstDefinition definition) : GlobalSymbol
{
    private BaroConstDefinition _definition = definition;
    public override BaroConstDefinition Definition => _definition;

    public void Update(BaroConstDefinition definition) => _definition = definition;
}

public class ImportAliasSymbol : Symbol
{
    public ImportAliasSymbol(BaroImport import)
    {
        if (import.ResolvedPath is not { } resolvedPath)
            throw new BaroCompilationException($"Cannot generate symbol for unresolved import: {import}");
        if (import.Alias is null)
            throw new BaroCompilationException($"Cannot generate symbol for import without alias: {import}");

        Import = import;
        Path = resolvedPath;
        Name = import.Alias.Name;
    }

    public BaroImport Import { get; }
    public AbsolutePath Path { get; }
    public override string Name { get; }
}

public class UnresolvedSymbol(string name) : Symbol
{
    public override string Name => name;
}