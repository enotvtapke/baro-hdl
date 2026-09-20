namespace Compiler;

public class BaroCompiler
{
    private const string Usage = "Usage: baro <file.baro> [--ids]\n  --ids  print symbol ids next to names (debug output, not re-parseable)";

    public static int Main(string[] args)
    {
        var flags = args.Where(a => a.StartsWith("--")).ToList();
        var paths = args.Where(a => !a.StartsWith("--")).ToList();

        if (paths.Count != 1 || flags.Any(f => f != "--ids"))
        {
            Console.Error.WriteLine(Usage);
            return BaroDriver.UsageError;
        }

        return new BaroDriver().Run(paths[0], showSymbolIds: flags.Contains("--ids"));
    }
}
