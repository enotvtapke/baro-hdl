using Compiler.Diagnostics;
using Compiler.Ir;
using Compiler.Source;
using Compiler.Support;

namespace Compiler.Lowerings;

public sealed class BaroResolver(
    DiagnosticsContainer diagnostics,
    IReadOnlyDictionary<AbsolutePath, BaroModuleEntry> modules,
    SymbolsManager symbolsManager
) : BaroTransformer
{
    public override BaroNode VisitBaroReference(BaroReference node)
    {
        return node with
        {
            Symbol = symbolsManager.Lookup(node.Name.Name, node.SourceSection)
        };
    }

    public override BaroDefineVarStatement VisitBaroDefineVarStatement(BaroDefineVarStatement node)
    {
        symbolsManager.Define(SymbolFactory.SymbolFor(node));
        return base.VisitBaroDefineVarStatement(node);
    }

    public override BaroMacroDefinition VisitBaroMacroDefinition(BaroMacroDefinition node)
    {
        symbolsManager.EnterScope();
        var baroMacroDefinition = base.VisitBaroMacroDefinition(node);
        symbolsManager.ExitScope();
        return baroMacroDefinition;
    }

    public override BaroParameter VisitBaroParameter(BaroParameter node)
    {
        symbolsManager.Define(SymbolFactory.SymbolFor(node));
        return base.VisitBaroParameter(node);
    }

    public override BaroInputDeclaration VisitBaroInputDeclaration(BaroInputDeclaration node)
    {
        symbolsManager.Define(SymbolFactory.SymbolFor(node));
        return base.VisitBaroInputDeclaration(node);
    }

    public override BaroImport VisitBaroImport(BaroImport node)
    {
        if (node.Alias is not null) symbolsManager.Define(SymbolFactory.SymbolFor(node));
        return base.VisitBaroImport(node);
    }

    public override BaroNode VisitBaroMemberAccess(BaroMemberAccess node)
    {
        IBaroExpression e = VisitAndCast(node.Target);
        if (e is BaroReference { Symbol: ImportAliasSymbol symbol })
        {
            if (modules[symbol.Path].publicGlobals.TryGetValue(node.MemberName.Name, out var globalSymbol))
            {
                return new BaroReference(node.MemberName, globalSymbol) { SourceSection = node.SourceSection };
            }
        }

        return node with
        {
            Target = VisitAndCast(node.Target),
            MemberName = VisitAndCast(node.MemberName)
        };
    }
}

public class Scope
{
    private readonly Dictionary<string, Symbol> _definitions = new();
    public Scope? Parent;

    public Symbol? Lookup(string name) => _definitions.TryGetValue(name, out var s) ? s : Parent?.Lookup(name);

    public void Define(Symbol symbol) => _definitions[symbol.Name] = symbol;
}

public sealed class SymbolsManager(
    AbsolutePath module,
    // IReadOnlyList<AbsolutePath> imports,
    // IReadOnlyDictionary<string, ModuleSymbol> importAliases,
    IReadOnlyDictionary<AbsolutePath, BaroModuleEntry> modules,
    DiagnosticsContainer diagnostics
)
{
    private Dictionary<string, ImportAliasSymbol> _importAliases = [];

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
        if (_currentScope == null)
        {
            if (symbol is not ImportAliasSymbol importAliasSymbol)
                throw new BaroCompilationException("Cannot declare name in top level scope");
            if (_importAliases.TryGetValue(importAliasSymbol.Name, out var previous))
            {
                diagnostics.Error(
                    importAliasSymbol.Import.SourceSection,
                    $"Redefinition of import alias declared at {previous.Import}"
                );
            }
            _importAliases.Add(importAliasSymbol.Name, importAliasSymbol);
        }
        else
        {
            _currentScope.Define(symbol);
        }
    }

    public Symbol Lookup(string name, SourceSection referenceSourceSection)
    {
        var symbol = _currentScope?.Lookup(name);
        if (symbol != null) return symbol;
        if (modules[module].publicGlobals.TryGetValue(name, out var globalSymbol)) return globalSymbol;
        if (modules[module].privateGlobals.TryGetValue(name, out globalSymbol)) return globalSymbol;
        if (_importAliases.TryGetValue(name, out var moduleSymbol)) return moduleSymbol;
        List<GlobalSymbol> imported = [];
        foreach (var import in modules[module].module.Imports.Select(i =>
                     i.ResolvedPath ?? throw new BaroCompilationException($"Import is unresolved: {i}")))
        {
            if (!modules[import].publicGlobals.TryGetValue(name, out var candidate)) continue;
            imported.Add(candidate);
        }

        switch (imported.Count)
        {
            case 0:
                diagnostics.Error(referenceSourceSection, "Unresolved reference");
                return SymbolFactory.UnresolvedSymbol();
            case 1:
                return imported.First();
            default:
                diagnostics.Error(referenceSourceSection,
                    $"Ambiguous reference '{name}': {imported.Select(i => i.Definition.SourceSection)}");
                return imported.First();
        }
    }
}