using Compiler.Source;
using Compiler.Support;

namespace Compiler.Ir;

public abstract class Symbol
{
    public required long Id { get; init; }
    public abstract string Name { get; }
}

public abstract class DeclaredSymbol : Symbol
{
    public abstract IBaroNode Owner { get; }
}

public abstract class DefinitionSymbol : DeclaredSymbol
{
    public abstract override IBaroDefinition Owner { get; }

    public override string Name => Owner.Name.Name;
}

public class VarSymbol(BaroDefineVarStatement owner) : DeclaredSymbol
{
    private BaroDefineVarStatement _owner = owner;
    public override BaroDefineVarStatement Owner => _owner;
    public override string Name => Owner.Name.Name;

    public void Update(BaroDefineVarStatement owner) => _owner = owner;
}

public class MacroSymbol(BaroMacroDefinition owner) : DefinitionSymbol
{
    private BaroMacroDefinition _owner = owner;
    public override BaroMacroDefinition Owner => _owner;

    public void Update(BaroMacroDefinition owner) => _owner = owner;
}

public class BuiltInSymbol(BaroBuiltInDefinition owner) : DefinitionSymbol
{
    private BaroBuiltInDefinition _owner = owner;
    public override BaroBuiltInDefinition Owner => _owner;

    public void Update(BaroBuiltInDefinition owner) => _owner = owner;
}

public class ConstSymbol(BaroConstDefinition owner) : DefinitionSymbol
{
    private BaroConstDefinition _owner = owner;
    public override BaroConstDefinition Owner => _owner;

    public void Update(BaroConstDefinition owner) => _owner = owner;
}

public class ParamSymbol(BaroParameter owner) : DeclaredSymbol
{
    private BaroParameter _owner = owner;
    public override BaroParameter Owner => _owner;
    public override string Name => Owner.Name.Name;

    public void Update(BaroParameter owner) => _owner = owner;
}

public class ImportAliasSymbol : DeclaredSymbol
{
    public ImportAliasSymbol(BaroImport import)
    {
        if (import.ResolvedLocation is not { } resolvedLocation)
            throw new BaroCompilationException($"Cannot generate symbol for unresolved import: {import}");
        if (import.Alias is null)
            throw new BaroCompilationException($"Cannot generate symbol for import without alias: {import}");

        Owner = import;
        Location = resolvedLocation;
        Name = import.Alias.Name;
    }

    public override BaroImport Owner { get; }
    public ModuleLocation Location { get; }
    public override string Name { get; }
}

public class UnresolvedSymbol(string name) : Symbol
{
    public override string Name => name;
}
