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
    public const int DefaultRecursionLimit = 128;

    public Stage? StopAfter { get; init; }
    public bool ShowSymbolIds { get; init; }
    public bool PrintAfterAll { get; init; }
    public EmitKind Emit { get; init; } = EmitKind.Assembly;
    public string? OutputPath { get; init; }
    public int RecursionLimit { get; init; } = DefaultRecursionLimit;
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
        var sources = new SourceManager(_fileSystem);
        var entryPath = new AbsolutePath(Path.GetFullPath(path));
        if (!sources.Load(entryPath).TryGetValue(out var entryFile, out var error))
        {
            _error.WriteLine($"Cannot read file at path {path}: {error.Message}");
            return UsageError;
        }

        var pipeline = new Pipeline.Pipeline(
            new CompilationContext(diagnostics, sources, new SymbolFactory(), options.RecursionLimit)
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
            if (p.Modules.TryGetValue(p.EntryPath, out var module))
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

        new CircuitBoxLimits(diagnostics).Check(netlist);
        if (diagnostics.HasErrors) return null;

        var name = Path.GetFileNameWithoutExtension(program.EntryPath.FileName);
        return ItemAssemblyWriter.Write(netlist, CircuitBoxLayout.Arrange(netlist), name);
    }

    private void Report(Diagnostic diagnostic)
    {
        _error.WriteLine(DiagnosticRenderer.Render(diagnostic) + "\n");
    }
}
