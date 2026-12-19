using Compiler.Diagnostics;
using Compiler.Lowerings;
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

        var sourceRoots = options.SourceRoots.Select(root => new AbsolutePath(Path.GetFullPath(root))).ToList();
        if (sourceRoots.FirstOrDefault(root => !_fileSystem.DirectoryExists(root.Path)) is { } missingRoot)
        {
            _error.WriteLine($"Source root {missingRoot} is not a folder");
            return UsageError;
        }

        var compiled = Compilation.OfFile(
            new AbsolutePath(Path.GetFullPath(path)), CompilationOptionsOf(options, sourceRoots), _fileSystem
        );
        if (!compiled.TryGetValue(out var compilation, out var error))
        {
            _error.WriteLine($"Cannot read file at path {path}: {error.Message}");
            return UsageError;
        }

        return Emit(compilation, options) is { } emitted ? Write(emitted, options.OutputPath) : CompilationFailed;
    }

    private CompilationOptions CompilationOptionsOf(DriverOptions options, IReadOnlyList<AbsolutePath> sourceRoots) =>
        new()
        {
            SourceRoots = sourceRoots,
            Limits = options.Limits,
            Goal = options.Emit switch
            {
                EmitKind.Ir => CompilationGoal.Ir,
                EmitKind.Netlist => CompilationGoal.Netlist,
                _ => CompilationGoal.Circuit
            },
            StopAfter = options.StopAfter,
            OnDiagnostic = Report,
            AfterPass = options.PrintAfterAll ? (pass, program) => PrintAfterPass(pass, program, options) : null
        };

    private void PrintAfterPass(IPass pass, CompilationUnit program, DriverOptions options)
    {
        _error.WriteLine($"// ==== IR after {pass.Stage} ====");
        if (program.Modules.TryGetValue(program.EntryLocation, out var module))
            _error.Write(BaroPrinter.Print(module, options.ShowSymbolIds));
        else
            _error.WriteLine("// <no IR: pass failed>");
        _error.WriteLine();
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

    private static string? Emit(Compilation compilation, DriverOptions options)
    {
        if (compilation.Diagnostics.HasErrors) return null;
        if (compilation.Netlist is not { } netlist)
            return BaroPrinter.Print(compilation.Program.EntryModule, options.ShowSymbolIds);
        if (compilation.Circuit is not { } circuit) return NetlistPrinter.Print(netlist);

        var name = Path.GetFileNameWithoutExtension(compilation.Program.EntryLocation.PathInPackage);
        return ItemAssemblyWriter.Write(circuit.Netlist, circuit.Layout, name);
    }

    private void Report(Diagnostic diagnostic)
    {
        _error.WriteLine(DiagnosticRenderer.Render(diagnostic) + "\n");
    }
}
