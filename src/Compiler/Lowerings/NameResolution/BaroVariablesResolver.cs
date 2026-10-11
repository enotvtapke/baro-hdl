using Compiler.Diagnostics;
using Compiler.Ir;
using Compiler.Source;
using Compiler.Support;

namespace Compiler.Lowerings.NameResolution;

public sealed class BaroVariablesResolver(
    IReadOnlyDictionary<AbsolutePath, BaroModule> modules,
    SymbolFactory symbolFactory,
    DiagnosticsContainer diagnostics
) : BaroTransformer
{
    private readonly Dictionary<AbsolutePath, ModuleScope> _scopes = [];
    private readonly Dictionary<string, ImportAliasSymbol> _importAliases = [];
    private readonly ScopeStack _localsScope = new();
    private BaroModule? _module;

    private BaroModule Module => _module ?? throw new BaroCompilationException("No module is being resolved");

    private ModuleScope Scope => ScopeOf(Module.SourceSection.SourceFile.Path);

    public override BaroModule VisitBaroModule(BaroModule node)
    {
        _module = node;
        _importAliases.Clear();
        var resolved = base.VisitBaroModule(node);
        _module = null;
        return resolved;
    }

    public override BaroNode VisitBaroReference(BaroReference node) =>
        node with
        {
            Symbol = Lookup(node)
        };

    public override BaroBlock VisitBaroBlock(BaroBlock node)
    {
        var statements = new List<IBaroStatement>(node.Statements.Count);
        foreach (var statement in node.Statements)
        {
            switch (statement)
            {
                case BaroDefineVarStatement stmt:
                    var bound = symbolFactory.Bind(stmt);
                    statements.Add(bound);
                    if (_localsScope.LookupLocal(stmt.Name.Name) is { } previous)
                    {
                        switch (previous)
                        {
                            case VarSymbol { Owner: var d }:
                                diagnostics.Error(stmt, $"Variable {stmt.Name} is already defined at {d.SourceSection}");
                                break;
                            case ParamSymbol { Owner: var p }:
                                diagnostics.Error(stmt, $"Variable {stmt.Name} conflicts with parameter declared at {p.SourceSection}");
                                break;
                            default: 
                                throw new BaroCompilationException($"Unexpected symbol kind in locals scope: {previous.GetType().Name} for '{stmt.Name.Name}'");
                        }
                        continue;
                    }
                    _localsScope.Define(bound.Symbol!);
                    break;
                default:
                    statements.Add(statement);
                    break;
            }
        }
        return base.VisitBaroBlock(node with { Statements = statements });
    }

    public override BaroMacroDefinition VisitBaroMacroDefinition(BaroMacroDefinition node)
    {
        _localsScope.EnterScope();
        var baroMacroDefinition = base.VisitBaroMacroDefinition(node);
        _localsScope.ExitScope();

        return baroMacroDefinition;
    }

    public override BaroNode VisitBaroBuiltInDefinition(BaroBuiltInDefinition node)
    {
        _localsScope.EnterScope();
        var definition = base.VisitBaroBuiltInDefinition(node);
        _localsScope.ExitScope();

        return definition;
    }

    public override BaroParameter VisitBaroParameter(BaroParameter node)
    {
        var resolved = symbolFactory.Bind(base.VisitBaroParameter(node));
        var previousDeclaration = _localsScope.Define(resolved.Symbol!);
        if (previousDeclaration is ParamSymbol paramSymbol)
            diagnostics.Error(
                node,
                $"Redeclaration of macro parameter {node.Name} already declared at {paramSymbol.Owner.SourceSection}"
            );
        return resolved;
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
            if (ScopeOf(symbol.Path).PublicGlobals.TryGetValue(node.MemberName.Name, out var globalSymbol))
            {
                return new BaroReference(node.MemberName)
                {
                    SourceSection = node.SourceSection, Symbol = globalSymbol
                };
            }

            if (node.MemberName.Name == Constants.MainIdentifier.Name)
            {
                return new BaroReference(node.MemberName)
                {
                    SourceSection = node.SourceSection, Symbol = modules[symbol.Path].Main.Symbol
                };
            }

            diagnostics.Error(
                node.MemberName,
                $"Member {node.MemberName} is not found in module '{symbol.Owner.Path}'"
            );
            return new BaroReference(node.MemberName)
            {
                SourceSection = node.SourceSection, Symbol = symbolFactory.UnresolvedSymbol(node.MemberName.Name)
            };
        }

        return node with
        {
            Target = target,
            MemberName = VisitAndCast(node.MemberName)
        };
    }

    private void DefineImportAlias(ImportAliasSymbol alias)
    {
        if (Scope.PublicGlobals.TryGetValue(alias.Name, out var global) ||
            Scope.PrivateGlobals.TryGetValue(alias.Name, out global))
        {
            diagnostics.Error(
                alias.Owner,
                $"Import alias '{alias.Name}' conflicts with definition at {global.Owner.SourceSection}"
            );
            return;
        }
        if (_importAliases.TryGetValue(alias.Name, out var previous))
        {
            diagnostics.Error(
                alias.Owner,
                $"Redefinition of import alias declared at {previous.Owner.SourceSection}"
            );
            return;
        }

        _importAliases[alias.Name] = alias;
    }

    private Symbol Lookup(BaroReference reference)
    {
        var name = reference.Name.Name;
        var symbol = _localsScope.Lookup(name);
        if (symbol != null) return symbol;
        if (Scope.PublicGlobals.TryGetValue(name, out var globalSymbol)) return globalSymbol;
        if (Scope.PrivateGlobals.TryGetValue(name, out globalSymbol)) return globalSymbol;
        if (_importAliases.TryGetValue(name, out var moduleSymbol)) return moduleSymbol;
        List<DefinitionSymbol> candidates = [];
        foreach (var import in Module.Imports.Select(i =>
                     i.ResolvedPath ?? throw new BaroCompilationException($"Import is unresolved: {i}")
                 ))
        {
            if (!ScopeOf(import).PublicGlobals.TryGetValue(name, out var candidate)) continue;
            candidates.Add(candidate);
        }

        switch (candidates.Count)
        {
            case 0:
                if (ScopeOf(Constants.PreludeSourceSection.SourceFile.Path).PublicGlobals
                    .TryGetValue(name, out var builtIn))
                    return builtIn;
                diagnostics.Error(reference, $"Unresolved reference '{name}'");
                return symbolFactory.UnresolvedSymbol(name);
            case 1:
                return candidates.First();
            default:
                diagnostics.Error(reference,
                    $"Ambiguous reference '{name}' could point to:\n  {string.Join("\n  ", candidates.Select(i => i.Owner.SourceSection))}");
                return candidates.First();
        }
    }
    
    private ModuleScope ScopeOf(AbsolutePath path)
    {
        if (_scopes.TryGetValue(path, out var scope)) return scope;
        scope = ModuleScope.Of(modules[path]);
        _scopes[path] = scope;
        return scope;
    }
    
    private sealed record ModuleScope(
        IReadOnlyDictionary<string, DefinitionSymbol> PublicGlobals,
        IReadOnlyDictionary<string, DefinitionSymbol> PrivateGlobals
    )
    {
        public static ModuleScope Of(BaroModule module)
        {
            var publicGlobals = new Dictionary<string, DefinitionSymbol>();
            var privateGlobals = new Dictionary<string, DefinitionSymbol>();
            foreach (var definition in module.GlobalDefinitions)
            {
                if (definition.Symbol is not { } symbol)
                    throw new BaroCompilationException($"Definition '{definition.Name.Name}' is not bound");
                var globals = definition.Visibility == Visibility.Public ? publicGlobals : privateGlobals;
                globals.TryAdd(definition.Name.Name, symbol);
            }

            return new ModuleScope(publicGlobals, privateGlobals);
        }
    }
}