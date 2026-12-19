using Compiler.Diagnostics;
using Compiler.Ir;
using Compiler.Parser;
using Compiler.Source;
using Compiler.Support;

namespace Compiler.Lowerings.NameResolution;

public class BaroImportsResolver(
    DiagnosticsContainer diagnostics,
    SourceManager sourceManager,
    SymbolFactory symbolFactory
)
{
    public IReadOnlyDictionary<ModuleLocation, BaroModule?> Resolve(BaroModule module)
    {
        var resolvedModules = new Dictionary<ModuleLocation, BaroModule?>();
        ResolveInternal(BuiltIns.Prelude, new Stack<ModuleLocation>(), resolvedModules);
        ResolveInternal(module, new Stack<ModuleLocation>(), resolvedModules);
        return resolvedModules;
    }

    private void ResolveInternal(
        BaroModule module,
        Stack<ModuleLocation> resolvingModules,
        Dictionary<ModuleLocation, BaroModule?> resolvedModules
    )
    {
        var importerLocation = module.SourceSection.SourceModule.Location;

        resolvingModules.Push(importerLocation);
        var imports = new List<BaroImport>(module.Imports.Count);
        foreach (var import in module.Imports)
        {
            if (!sourceManager.ResolveImport(importerLocation, import.Path).TryGetValue(out var targetLocation, out var error))
            {
                diagnostics.Error(import, $"Cannot resolve import '{import.Path}': {error.Message}");
                continue;
            }

            imports.Add(import with { ResolvedLocation = targetLocation });
            if (resolvedModules.ContainsKey(targetLocation)) continue;

            if (resolvingModules.Contains(targetLocation))
            {
                var importsChain = resolvingModules.Reverse().SkipWhile(p => p != targetLocation);
                diagnostics.Error(
                    import,
                    $"Circular import detected:\n{string.Join(" -> ", importsChain)} -> {targetLocation}"
                );
                continue;
            }

            sourceManager.Load(targetLocation).Either(
                e =>
                {
                    diagnostics.Error(import, $"Cannot resolve import '{import.Path}': {e.Message}");
                    resolvedModules.Add(targetLocation, null);
                },
                source =>
                {
                    if (Parsing.Parse(source, diagnostics) is { } imported)
                    {
                        ResolveInternal(imported, resolvingModules, resolvedModules);
                    }
                    else
                    {
                        resolvedModules.Add(targetLocation, null);
                    }
                }
            );
        }

        Dictionary<string, IBaroDefinition> definitionsByName = [];
        List<IBaroDefinition> definitions = new(module.GlobalDefinitions.Count);
        foreach (var definition in module.GlobalDefinitions)
        {
            var name = definition.Name.Name;
            if (name == Constants.MainIdentifier.Name)
            {
                diagnostics.Error(
                    definition,
                    $"Name '{name}' is reserved and cannot be used as macros name"
                );
                definitions.Add(symbolFactory.Bind(definition));
                continue;
            }

            if (definitionsByName.TryGetValue(name, out var value))
            {
                diagnostics.Error(
                    definition,
                    $"'{name}' is already declared in this module at {value.SourceSection}"
                );
                definitions.Add(symbolFactory.Bind(definition));
                continue;
            }

            var bound = symbolFactory.Bind(definition);
            definitionsByName[name] = bound;
            definitions.Add(bound);
        }

        resolvedModules.Add(
            importerLocation,
            module with
            {
                Imports = imports, GlobalDefinitions = definitions, Main = symbolFactory.Bind(module.Main)
            }
        );
        resolvingModules.Pop();
    }
}