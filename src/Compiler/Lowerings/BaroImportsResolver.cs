using Compiler.Diagnostics;
using Compiler.FileSystem;
using Compiler.Ir;
using Compiler.Parser;

namespace Compiler.Lowerings;

// TODO Path case sensitivity is not enforced. Windows and linux behaviour diverges
public class BaroImportsResolver(DiagnosticsContainer diagnostics, SourceManager sourceManager)
{
    public IReadOnlyDictionary<AbsolutePath, BaroModule> Resolve(BaroModule module)
    {
        var resolvedModules = new Dictionary<AbsolutePath, BaroModule>();
        ResolveInternal(module, new Stack<AbsolutePath>(), resolvedModules);
        return resolvedModules;
    }

    private void ResolveInternal(
        BaroModule module,
        Stack<AbsolutePath> resolvingModules,
        Dictionary<AbsolutePath, BaroModule> resolvedModules
    )
    {
        var importerPath = module.SourceSection.SourceFile.Path;

        resolvingModules.Push(importerPath);
        foreach (var import in module.Imports)
        {
            var targetPath = sourceManager.ResolveImport(importerPath, import.Path);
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

        resolvedModules.Add(importerPath, module);
        resolvingModules.Pop();
    }
}