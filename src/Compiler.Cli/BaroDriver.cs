using Compiler.Diagnostics;
using Compiler.Lowerings;
using Compiler.Lowerings.NameResolution;
using Compiler.Netlist;
using Compiler.Pipeline;
using Compiler.Source;
using Compiler.Target;

namespace Compiler.Cli;

public enum EmitKind
{
    Ir,
    Netlist,
    Assembly
}

public sealed record DriverOptions
{
    public Stage? StopAfter { get; init; }
    public bool ShowSymbolIds { get; init; }
    public bool PrintAfterAll { get; init; }
    public EmitKind Emit { get; init; } = EmitKind.Assembly;
    public string? OutputPath { get; init; }
    public CompilerLimits Limits { get; init; } = new();
    public IReadOnlyList<string> SourceRoots { get; init; } = [];
}

public sealed class BaroDriver(TextWriter? output = null, TextWriter? error = null, IFileSystem? fileSystem = null)
{
    public const int Success = 0;
    public const int CompilationFailed = 1;
    public const int UsageError = 2;

    private readonly TextWriter _output = output ?? Console.Out;
    private readonly TextWriter _error = error ?? Console.Error;
    private readonly IFileSystem _fileSystem = fileSystem ?? new FileSystem();

    public int Run(string path, DriverOptions? options = null)
    {
        options ??= new DriverOptions();

        var diagnostics = new DiagnosticsContainer(Report);
        var sourceRoots = options.SourceRoots.Select(root => new AbsolutePath(Path.GetFullPath(root))).ToList();
        if (sourceRoots.FirstOrDefault(root => !_fileSystem.DirectoryExists(root.Path)) is { } missingRoot)
        {
            _error.WriteLine($"Source root {missingRoot} is not a folder");
            return UsageError;
        }

        var sources = new SourceManager(sourceRoots, _fileSystem);
        var entry = sources.ToModule(new AbsolutePath(Path.GetFullPath(path)));
        if (!sources.Load(entry).TryGetValue(out var entryFile, out var error))
        {
            _error.WriteLine($"Cannot read file at path {path}: {error.Message}");
            return UsageError;
        }

        var pipeline = new Pipeline.Pipeline(
            new CompilationContext(diagnostics, sources, new SymbolFactory(), options.Limits)
        );
        var program = pipeline.Run(
            new CompilationUnit(entryFile),
            options.StopAfter,
            options.PrintAfterAll ? PrintAfterPass : null
        );

        if (diagnostics.HasErrors || Emit(program, options, diagnostics) is not { } emitted) return CompilationFailed;

        return Write(emitted, options.OutputPath);

        void PrintAfterPass(IPass pass, CompilationUnit p)
        {
            _error.WriteLine($"// ==== IR after {pass.Stage} ====");
            if (p.Modules.TryGetValue(p.EntryLocation, out var module))
                _error.Write(BaroPrinter.Print(module, options.ShowSymbolIds));
            else
                _error.WriteLine("// <no IR: pass failed>");
            _error.WriteLine();
        }
    }

    private int Write(string emitted, string? outputPath)
    {
        if (outputPath is null)
        {
            _output.Write(emitted);
            return Success;
        }

        try
        {
            _fileSystem.WriteAllText(outputPath, emitted);
            return Success;
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            _error.WriteLine($"Cannot write file at path {outputPath}: {ex.Message}");
            return UsageError;
        }
    }

    private static string? Emit(CompilationUnit program, DriverOptions options, DiagnosticsContainer diagnostics)
    {
        if (options.StopAfter is not null || options.Emit == EmitKind.Ir)
            return BaroPrinter.Print(program.EntryModule, options.ShowSymbolIds);

        var netlist = new IrToNetlistTranslator().Translate(program.EntryModule);
        if (options.Emit == EmitKind.Netlist) return NetlistPrinter.Print(netlist);

        var name = Path.GetFileNameWithoutExtension(program.EntryLocation.PathInPackage);
        return Circuit.Place(netlist, diagnostics) is { } circuit
            ? ItemAssemblyWriter.Write(circuit.Netlist, circuit.Layout, name)
            : null;
    }

    private void Report(Diagnostic diagnostic)
    {
        _error.WriteLine(DiagnosticRenderer.Render(diagnostic) + "\n");
    }
}
