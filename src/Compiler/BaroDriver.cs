using Compiler.Diagnostics;
using Compiler.Lowerings;
using Compiler.Lowerings.NameResolution;
using Compiler.Parser;
using Compiler.Source;
using Compiler.Support;

namespace Compiler;

public class BaroDriver
{
    private void Report(DiagnosticsContainer diagnostics)
    {
        if (diagnostics.Items.Count > 0)
            Console.Error.WriteLine(DiagnosticRenderer.RenderAll(diagnostics));
    }
    
    public void Run(string path)
    {
        var diagnostics = new DiagnosticsContainer();
        var sourceManager = new SourceManager(new FileSystem());
        var absolutePath = new AbsolutePath(Path.GetFullPath(path));
        if (!sourceManager.Load(absolutePath).TryGetValue(out var sourceFile, out var error))
        {
            Console.Error.WriteLine($"Cannot read file at path {path}: {error.Message}");
            return;
        }
        var baroModule = Parsing.Parse(sourceFile, diagnostics);
        if (baroModule is null && !diagnostics.HasErrors)
        {
            throw new BaroCompilationException("Parser failed but produced no diagnostic errors");
        }
        Report(diagnostics);
        if (diagnostics.HasErrors) return;
        var symbolFactory = new SymbolFactory();
        var baroImportsResolver = new BaroImportsResolver(diagnostics, sourceManager, symbolFactory);
        var moduleEntries = baroImportsResolver.Resolve(baroModule!);
        Report(diagnostics);
        if (diagnostics.HasErrors) return;
        if (moduleEntries.Any(e => e.Value is null))
            throw new BaroCompilationException("Imports resolution phase failed to resolve import but produced no diagnostic errors");
        var modules = moduleEntries.Select(d =>
        {
            var resolvedModule = d.Value!;
            var baro = new BaroVariablesResolver(resolvedModule, moduleEntries!, symbolFactory, diagnostics);
            return KeyValuePair.Create(d.Key, baro.VisitBaroModule(resolvedModule.Module));
        }).ToDictionary();
        Report(diagnostics);
        if (diagnostics.HasErrors) return;
        Console.Write(new BaroPrinter().VisitBaroModule(modules[absolutePath]));
    }
}