using Compiler.Diagnostics;
using Compiler.FileSystem;
using Compiler.Ir;
using Compiler.Parser;

namespace Compiler.Lowerings;

public class BaroImportsResolver(DiagnosticsContainer diagnostics, SourceManager sourceManager)
{
    public IReadOnlyDictionary<AbsolutePath, BaroModule> Resolve(BaroModule module)
    {
        var resolvedModules = new Dictionary<AbsolutePath, BaroModule>();
        ResolveInternal(module, [], resolvedModules);
        return resolvedModules;
    }

    private void ResolveInternal(
        BaroModule module,
        List<AbsolutePath> resolvingModules,
        Dictionary<AbsolutePath, BaroModule> resolvedModules
    )
    {
        var importerPath = module.SourceSection.SourceFile.Path;

        resolvingModules.Add(importerPath);
        foreach (var import in module.Imports)
        {
            var targetPath = sourceManager.ResolveImport(importerPath, import.Path);
            if (resolvedModules.ContainsKey(targetPath)) continue;
            var index = resolvingModules.IndexOf(targetPath);
            if (index != -1)
            {
                var importsChain = string
                    .Join(" -> ", resolvingModules.GetRange(index, resolvingModules.Count - index)
                    .Select(p => p.Path));
                diagnostics.Error(import.SourceSection, $"Circular import detected:\n{importsChain} -> {targetPath}");
                continue;
            }

            sourceManager.Load(targetPath).Either(
                e => diagnostics.Error(import.SourceSection, $"Cannot read module {targetPath}: {e.Message}"),
                source => ResolveInternal(Parsing.Parse(source, diagnostics), resolvingModules, resolvedModules)
            );
        }

        resolvedModules.Add(importerPath, module);
        resolvingModules.RemoveAt(resolvingModules.Count - 1);
    }
}