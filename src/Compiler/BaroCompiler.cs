using System.CommandLine;
using Compiler.Pipeline;

namespace Compiler;

public static class BaroCompiler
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

    private static readonly Option<int> RecursionLimit = CreateRecursionLimit();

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

    private static Option<int> CreateRecursionLimit() => new("--recursion-limit")
    {
        Description = "Maximum nesting depth of macro calls; deeper nesting is reported as recursion",
        HelpName = "depth",
        DefaultValueFactory = _ => CompilationContext.DefaultRecursionLimit,
        CustomParser = result =>
        {
            var text = result.Tokens.Count == 1 ? result.Tokens[0].Value : "";
            if (int.TryParse(text, out var limit) && limit >= 1) return limit;
            result.AddError($"--recursion-limit must be a positive integer, got '{text}'");
            return 0;
        }
    };

    private static RootCommand CreateRoot()
    {
        var root = new RootCommand("Baro HDL compiler") { File, Ids, PrintAfterAll, StopAfter, RecursionLimit };
        root.SetAction(parseResult =>
        {
            var options = new DriverOptions
            {
                StopAfter = parseResult.GetValue(StopAfter),
                ShowSymbolIds = parseResult.GetValue(Ids),
                PrintAfterAll = parseResult.GetValue(PrintAfterAll),
                RecursionLimit = parseResult.GetValue(RecursionLimit)
            };
            var configuration = parseResult.InvocationConfiguration;
            return new BaroDriver(configuration.Output, configuration.Error)
                .Run(parseResult.GetRequiredValue(File), options);
        });
        return root;
    }
}
