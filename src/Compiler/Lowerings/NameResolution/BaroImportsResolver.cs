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
    public IReadOnlyDictionary<AbsolutePath, BaroModuleEntry?> Resolve(BaroModule module)
    {
        var resolvedModules = new Dictionary<AbsolutePath, BaroModuleEntry?>();
        ResolveInternal(BuiltIns.Prelude, new Stack<AbsolutePath>(), resolvedModules);
        ResolveInternal(module, new Stack<AbsolutePath>(), resolvedModules);
        return resolvedModules;
    }

    private void ResolveInternal(
        BaroModule module,
        Stack<AbsolutePath> resolvingModules,
        Dictionary<AbsolutePath, BaroModuleEntry?> resolvedModules
    )
    {
        var importerPath = module.SourceSection.SourceFile.Path;

        resolvingModules.Push(importerPath);
        var imports = new List<BaroImport>(module.Imports.Count);
        foreach (var import in module.Imports)
        {
            var targetPath = sourceManager.ResolveImport(importerPath, import.Path);
            imports.Add(import with { ResolvedPath = targetPath });
            if (resolvedModules.ContainsKey(targetPath)) continue;

            if (resolvingModules.Contains(targetPath))
            {
                var importsChain = resolvingModules.Reverse().SkipWhile(p => p != targetPath);
                diagnostics.Error(
                    import,
                    $"Circular import detected:\n{string.Join(" -> ", importsChain)} -> {targetPath}"
                );
                continue;
            }

            sourceManager.Load(targetPath).Either(
                e =>
                {
                    diagnostics.Error(import, $"Cannot read module {targetPath}: {e.Message}");
                    resolvedModules.Add(targetPath, null);
                },
                source =>
                {
                    if (Parsing.Parse(source, diagnostics) is { } imported)
                    {
                        ResolveInternal(imported, resolvingModules, resolvedModules);
                    }
                    else
                    {
                        resolvedModules.Add(targetPath, null);
                    }
                }
            );
        }

        Dictionary<string, IBaroDefinition> definitionsByName = [];
        List<IBaroDefinition> definitions = new(module.GlobalDefinitions.Count);
        Dictionary<string, DefinitionSymbol> publicDefinitions = [];
        Dictionary<string, DefinitionSymbol> privateDefinitions = [];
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

            if (bound.Visibility == Visibility.Public)
            {
                publicDefinitions.Add(name, bound.Symbol!);
            }
            else
            {
                privateDefinitions.Add(name, bound.Symbol!);
            }
        }

        resolvedModules.Add(
            importerPath,
            new BaroModuleEntry(
                module with
                {
                    Imports = imports, GlobalDefinitions = definitions, Main = symbolFactory.Bind(module.Main)
                },
                publicDefinitions,
                privateDefinitions
            )
        );
        resolvingModules.Pop();
    }
}