using Compiler.Diagnostics;
using Compiler.Ir;
using Compiler.Parser;
using Compiler.Source;

namespace Compiler.UnitTests;

internal static class TestUtils
{
    internal static BaroModule Parse(string text, string path="/tmp/Fake.trm")
    {
        var diagnostics = new DiagnosticsContainer();
        var module = Parsing.Parse(new SourceFile(new AbsolutePath(path), text), diagnostics);

        if (module is null)
        {
            var errors = string.Join("\n", diagnostics.Items.Select(d => $"{d.Span}: {d.Message}"));
            throw new InvalidOperationException($"Parsing failed:\n{errors}");
        }

        return module;
    }
    
    internal static string TestDataPath(string testDataPath) =>
        Path.Combine(
            AppContext.BaseDirectory,
            "TestData",
            testDataPath
        );

    internal static string ReadFromTestData(string testDataPath) =>
        File.ReadAllText(TestDataPath(testDataPath));
}
