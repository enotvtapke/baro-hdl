using System.Reflection;
using Compiler.Diagnostics;
using Compiler.Ir;
using Compiler.Parser;
using Compiler.Source;

namespace Compiler.UnitTests;

internal static class TestUtils
{
    internal static BaroModule Parse(string text, string path="/tmp/Fake.baro")
    {
        var diagnostics = new DiagnosticsContainer();
        var file = new AbsolutePath(path);
        var module = Parsing.Parse(new SourceModule(new ModuleLocation(new FolderPackage(file.Parent), file.FileName), text), diagnostics);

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

    internal static string SourceTestDataRoot { get; } =
        typeof(TestUtils).Assembly
            .GetCustomAttributes<AssemblyMetadataAttribute>()
            .First(a => a.Key == "TestDataRoot")
            .Value!;
}

internal sealed class InMemoryFileSystem(IReadOnlyDictionary<string, string> files) : IFileSystem
{
    public Dictionary<string, string> Written { get; } = [];

    public string ReadAllText(string path) =>
        files.TryGetValue(path, out var text) ? text : throw new FileNotFoundException(path);

    public bool DirectoryExists(string path) =>
        files.Keys.Any(file => file.StartsWith(path + Path.DirectorySeparatorChar, StringComparison.Ordinal));

    public void WriteAllText(string path, string text) => Written[path] = text;
}
