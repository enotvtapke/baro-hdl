using Compiler.Diagnostics;
using Compiler.Ir;
using Compiler.Parser;
using Compiler.Source;

namespace Compiler.Lowerings;

public class BaroImportsResolver(
    DiagnosticsContainer diagnostics,
    SourceManager sourceManager,
    SymbolFactory symbolFactory
)
{
    public IReadOnlyDictionary<AbsolutePath, BaroModuleEntry> Resolve(BaroModule module)
    {
        var resolvedModules = new Dictionary<AbsolutePath, BaroModuleEntry>();
        ResolveInternal(module, new Stack<AbsolutePath>(), resolvedModules);
        return resolvedModules;
    }

    private void ResolveInternal(
        BaroModule module,
        Stack<AbsolutePath> resolvingModules,
        Dictionary<AbsolutePath, BaroModuleEntry> resolvedModules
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
                    import.SourceSection,
                    $"Circular import detected:\n{string.Join(" -> ", importsChain)} -> {targetPath}"
                );
                continue;
            }

            sourceManager.Load(targetPath).Either(
                e => diagnostics.Error(import.SourceSection, $"Cannot read module {targetPath}: {e.Message}"),
                source => ResolveInternal(Parsing.Parse(source, diagnostics), resolvingModules, resolvedModules)
            );
        }

        Dictionary<string, IBaroGlobalDefinition> definitions = [];
        foreach (var definition in module.Definitions)
        {
            var name = definition.Name.Name;
            if (definitions.TryGetValue(name, out var value))
            {
                diagnostics.Error(
                    definition.SourceSection,
                    $"'{name}' is already declared in this module. Previous declaration at {value.SourceSection}"
                );
            }

            definitions[name] = definition;
        }

        var definitionsByVisibility = definitions.ToLookup(d => d.Value.Visibility == Visibility.Public);
        var globalDefinitions = definitionsByVisibility[true].Select(d => symbolFactory.SymbolFor(d.Value))
            .ToDictionary(d => d.Name);
        var privateDefinitions = definitionsByVisibility[false].Select(d => symbolFactory.SymbolFor(d.Value))
            .ToDictionary(d => d.Name);

        resolvedModules.Add(
            importerPath,
            new BaroModuleEntry(
                module with
                {
                    Imports = imports, Main = module.Main with { Symbol = symbolFactory.SymbolFor(module.Main) }
                },
                globalDefinitions,
                privateDefinitions
            )
        );
        resolvingModules.Pop();
    }
}