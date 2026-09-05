using Compiler.Diagnostics;
using Compiler.Ir;
using Compiler.Source;
using Compiler.Support;

namespace Compiler.Lowerings;

public sealed class BaroResolver(
    BaroModuleEntry resolvedModule,
    IReadOnlyDictionary<AbsolutePath, BaroModuleEntry> modules,
    SymbolFactory symbolFactory,
    DiagnosticsContainer diagnostics
) : BaroTransformer
{
    private readonly Dictionary<string, ImportAliasSymbol> _importAliases = [];
    private readonly ScopeStack _localsScope = new();
    
    public override BaroNode VisitBaroReference(BaroReference node)
    {
        return node with
        {
            Symbol = Lookup(node.Name.Name, node.SourceSection)
        };
    }

    public override BaroDefineVarStatement VisitBaroDefineVarStatement(BaroDefineVarStatement node)
    {
        _localsScope.Define(symbolFactory.SymbolFor(node));
        return base.VisitBaroDefineVarStatement(node);
    }

    public override BaroMacroDefinition VisitBaroMacroDefinition(BaroMacroDefinition node)
    {
        _localsScope.EnterScope();
        var baroMacroDefinition = base.VisitBaroMacroDefinition(node);
        _localsScope.ExitScope();
        return baroMacroDefinition;
    }

    public override BaroParameter VisitBaroParameter(BaroParameter node)
    {
        _localsScope.Define(symbolFactory.SymbolFor(node));
        return base.VisitBaroParameter(node);
    }

    public override BaroImport VisitBaroImport(BaroImport node)
    {
        if (node.Alias is not null) DefineImportAlias(symbolFactory.SymbolFor(node));
        return base.VisitBaroImport(node);
    }

    public override BaroNode VisitBaroMemberAccess(BaroMemberAccess node)
    {
        IBaroExpression target = VisitAndCast(node.Target);
        if (target is BaroReference { Symbol: ImportAliasSymbol symbol })
        {
            if (modules[symbol.Path].PublicGlobals.TryGetValue(node.MemberName.Name, out var globalSymbol))
            {
                return new BaroReference(node.MemberName, globalSymbol) { SourceSection = node.SourceSection };
            }

            if (node.MemberName.Name == Constants.MainIdentifier.Name)
            {
                return new BaroReference(node.MemberName, modules[symbol.Path].Module.Main.Symbol)
                {
                    SourceSection = node.SourceSection
                };
            }
        }

        return node with
        {
            Target = target,
            MemberName = VisitAndCast(node.MemberName)
        };
    }
    
    private void DefineImportAlias(ImportAliasSymbol alias)
    {
        if (_importAliases.TryGetValue(alias.Name, out var previous))
        {
            diagnostics.Error(
                alias.Import.SourceSection,
                $"Redefinition of import alias declared at {previous.Import.SourceSection}"
            );
            return;
        }

        _importAliases[alias.Name] = alias;
    }

    private Symbol Lookup(string name, SourceSection referenceSourceSection)
    {
        var symbol = _localsScope.Lookup(name);
        if (symbol != null) return symbol;
        if (resolvedModule.PublicGlobals.TryGetValue(name, out var globalSymbol)) return globalSymbol;
        if (resolvedModule.PrivateGlobals.TryGetValue(name, out globalSymbol)) return globalSymbol;
        if (_importAliases.TryGetValue(name, out var moduleSymbol)) return moduleSymbol;
        List<GlobalSymbol> imported = [];
        foreach (var import in resolvedModule.Module.Imports.Select(i =>
                     i.ResolvedPath ?? throw new BaroCompilationException($"Import is unresolved: {i}")
                 ))
        {
            if (!modules[import].PublicGlobals.TryGetValue(name, out var candidate)) continue;
            imported.Add(candidate);
        }

        switch (imported.Count)
        {
            case 0:
                diagnostics.Error(referenceSourceSection, "Unresolved reference");
                return symbolFactory.UnresolvedSymbol();
            case 1:
                return imported.First();
            default:
                diagnostics.Error(referenceSourceSection,
                    $"Ambiguous reference '{name}' could point to:\n {string.Join('\n', imported.Select(i => i.Definition.SourceSection))}");
                return imported.First();
        }
    }
}
