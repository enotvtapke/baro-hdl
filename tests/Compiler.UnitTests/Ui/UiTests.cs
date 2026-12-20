using Compiler.Cli;
using static Compiler.UnitTests.TestUtils;

namespace Compiler.UnitTests.Ui;

public class UiTests
{
    private static readonly string Root = Path.Combine(SourceTestDataRoot, "Ui");

    public static TheoryData<string> Cases()
    {
        var data = new TheoryData<string>();
        var cases = Directory
            .EnumerateFiles(Root, "*.baro", SearchOption.AllDirectories)
            .Where(f => !Path.GetRelativePath(Root, f).Split(Path.DirectorySeparatorChar).Contains("auxiliary"))
            .Select(f => Path.GetRelativePath(Root, f).Replace(Path.DirectorySeparatorChar, '/'))
            .Order(StringComparer.Ordinal);
        foreach (var c in cases) data.Add(c);
        return data;
    }

    [Theory]
    [MemberData(nameof(Cases))]
    public void Case(string relativePath)
    {
        var path = Path.Combine(Root, relativePath);
        var directives = Directives.Parse(File.ReadAllText(path));

        var stdout = new StringWriter();
        var stderr = new StringWriter();
        var exitCode = BaroCli.Run([path, ..directives.CompileFlags.Select(InTestData)], stdout, stderr);

        Golden.Verify(Normalize(stderr.ToString()), Path.ChangeExtension(path, ".stderr"));
        Golden.Verify(Normalize(stdout.ToString()), Path.ChangeExtension(path, ".stdout"));
        Assert.Equal(directives.CheckFail ? BaroDriver.CompilationFailed : BaroDriver.Success, exitCode);
    }

    private static string Normalize(string output) => output.Replace(Root, "$DIR");

    private static string InTestData(string flag) => flag.Replace("$DIR", Root);

    private sealed record Directives(IReadOnlyList<string> CompileFlags, bool CheckFail)
    {
        private const string CompileFlagsPrefix = "// compile-flags:";
        private const string CheckFailDirective = "// check-fail";

        public static Directives Parse(string source)
        {
            var flags = new List<string>();
            var checkFail = false;
            foreach (var raw in source.Split('\n'))
            {
                var line = raw.Trim();
                if (!line.StartsWith("//", StringComparison.Ordinal)) break;
                if (line.StartsWith(CompileFlagsPrefix, StringComparison.Ordinal))
                    flags.AddRange(line[CompileFlagsPrefix.Length..].Split(' ', StringSplitOptions.RemoveEmptyEntries));
                else if (line == CheckFailDirective)
                    checkFail = true;
            }

            return new Directives(flags, checkFail);
        }
    }
}
