using System.CommandLine;
using Compiler.Pipeline;

namespace Compiler.Cli;

public static class BaroCli
{
    private static readonly Argument<string> File = new("file")
    {
        Description = "Source file to compile"
    };

    private static readonly Option<bool> Ids = new("--ids")
    {
        Description = "Print symbol ids next to names (debug output, not re-parseable)"
    };

    private static readonly Option<bool> PrintAfterAll = new("--print-after-all")
    {
        Description = "Dump the IR to stderr after every stage"
    };

    private static readonly Option<Stage?> StopAfter = new Option<Stage?>("--stop-after")
    {
        Description = "Stop after the given stage and print the IR as of that stage; runs all stages when omitted",
        HelpName = "stage"
    }.AcceptOnlyFromAmong(Enum.GetNames<Stage>());

    private static readonly string[] EmitKinds =
        Enum.GetNames<EmitKind>().Select(kind => kind.ToLowerInvariant()).ToArray();

    private static readonly Option<EmitKind> Emit = new Option<EmitKind>("--emit")
    {
        Description = "What to print once all stages have run",
        HelpName = string.Join('|', EmitKinds),
        DefaultValueFactory = _ => EmitKind.Assembly
    }.AcceptOnlyFromAmong(EmitKinds);

    private static readonly Option<string?> Output = new("--output", "-o")
    {
        Description = "Write the result to this file instead of standard output",
        HelpName = "file"
    };

    private static readonly Option<int> RecursionLimit = PositiveInt(
        "--recursion-limit", "depth", CompilerLimits.DefaultRecursionLimit,
        "Maximum nesting depth of macro calls; deeper nesting is reported as recursion"
    );

    private static readonly Option<int> ExpansionLimit = PositiveInt(
        "--expansion-limit", "calls", CompilerLimits.DefaultExpansionLimit,
        "Maximum number of macro calls expanded in one compilation"
    );

    private static readonly Option<string[]> SourceRoots = new("--source-roots")
    {
        Description = "Folders that contain packages, each subfolder is a package that imports can name",
        HelpName = "folder",
        AllowMultipleArgumentsPerToken = true
    };

    private static readonly RootCommand Root = CreateRoot();

    public static int Main(string[] args) => Run(args, Console.Out, Console.Error);

    public static int Run(string[] args, TextWriter output, TextWriter error)
    {
        var result = Root.Parse(args);
        if (result.Errors.Count > 0)
        {
            result.Invoke(new InvocationConfiguration { Output = error, Error = error });
            return BaroDriver.UsageError;
        }

        return result.Invoke(new InvocationConfiguration
        {
            Output = output,
            Error = error,
            EnableDefaultExceptionHandler = false
        });
    }

    private static RootCommand CreateRoot()
    {
        var root = new RootCommand("Baro HDL compiler")
        {
            File, Ids, PrintAfterAll, StopAfter, Emit, Output, RecursionLimit, ExpansionLimit, SourceRoots
        };
        root.SetAction(parseResult =>
        {
            var options = new DriverOptions
            {
                StopAfter = parseResult.GetValue(StopAfter),
                ShowSymbolIds = parseResult.GetValue(Ids),
                PrintAfterAll = parseResult.GetValue(PrintAfterAll),
                Emit = parseResult.GetValue(Emit),
                OutputPath = parseResult.GetValue(Output),
                Limits = new CompilerLimits
                {
                    RecursionLimit = parseResult.GetValue(RecursionLimit),
                    ExpansionLimit = parseResult.GetValue(ExpansionLimit)
                },
                SourceRoots = parseResult.GetValue(SourceRoots) ?? []
            };
            var configuration = parseResult.InvocationConfiguration;
            return new BaroDriver(configuration.Output, configuration.Error)
                .Run(parseResult.GetRequiredValue(File), options);
        });
        return root;
    }

    private static Option<int> PositiveInt(string name, string helpName, int defaultValue, string description) =>
        new(name)
        {
            Description = description,
            HelpName = helpName,
            DefaultValueFactory = _ => defaultValue,
            CustomParser = result =>
            {
                var text = result.Tokens.Count == 1 ? result.Tokens[0].Value : "";
                if (int.TryParse(text, out var limit) && limit >= 1) return limit;
                result.AddError($"{name} must be a positive integer, got '{text}'");
                return 0;
            }
        };
}
