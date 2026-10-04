using Compiler.Diagnostics;
using Compiler.Ir;
using Compiler.Lowerings.NameResolution;
using Compiler.Source;

namespace Compiler.UnitTests.Lowerings.NameResolution;

// TODO Should be refactored
public class BaroVariablesResolverTest
{
    private const string MainPath = "/tmp/Main.trm";

    private sealed class InMemoryFileSystem(Dictionary<string, string> files) : IFileSystem
    {
        public string ReadAllText(string path) =>
            files.TryGetValue(path, out var text) ? text : throw new FileNotFoundException(path);
    }

    private static (BaroModule Module, DiagnosticsContainer Diagnostics) Resolve(
        string mainSource,
        Dictionary<string, string>? otherFiles = null
    )
    {
        var files = new Dictionary<string, string>(otherFiles ?? []) { [MainPath] = mainSource };
        var diagnostics = new DiagnosticsContainer();
        var sourceManager = new SourceManager(new InMemoryFileSystem(files));
        var mainPath = new AbsolutePath(MainPath);
        if (!sourceManager.Load(mainPath).TryGetValue(out var source, out var error)) throw error;
        var parsed = Compiler.Parser.Parsing.Parse(source, diagnostics)
                     ?? throw new InvalidOperationException("Parsing failed");

        var symbolFactory = new SymbolFactory();
        var entries = new BaroImportsResolver(diagnostics, sourceManager, symbolFactory).Resolve(parsed);
        // TODO diagnostics.HasErrors should be checked just like in BaroDriver
        var modules = entries.ToDictionary(e => e.Key, e => e.Value!);
        var resolver = new BaroVariablesResolver(modules[mainPath], modules, symbolFactory, diagnostics);
        return (resolver.VisitBaroModule(modules[mainPath].Module), diagnostics);
    }

    private static Symbol CalleeSymbolOf(BaroModule module, int statementIndex = 0)
    {
        var statement = Assert.IsType<BaroDefineVarStatement>(module.Main.Body.Statements[statementIndex]);
        var call = Assert.IsType<BaroCall>(statement.Value);
        return Assert.IsType<BaroReference>(call.Callee).Symbol!;
    }

    [Fact]
    public void Lookup_ResolvesBuiltIn_WhenNothingElseMatches()
    {
        var (module, diagnostics) = Resolve("""
                                            input a
                                            sum = Adder(a, a)
                                            """);

        Assert.Empty(diagnostics.Items);
        var symbol = Assert.IsType<BuiltInSymbol>(CalleeSymbolOf(module));
        Assert.Equal("Adder", symbol.Name);
    }

    [Fact]
    public void Lookup_UserMacro_ShadowsBuiltIn()
    {
        var (module, diagnostics) = Resolve("""
                                            macro Adder(x, y) { x }

                                            input a
                                            sum = Adder(a, a)
                                            """);

        Assert.Empty(diagnostics.Items);
        var symbol = Assert.IsType<MacroSymbol>(CalleeSymbolOf(module));
        Assert.Equal("Adder", symbol.Name);
    }

    [Fact]
    public void Lookup_ImportedMacro_ShadowsBuiltIn()
    {
        var (module, diagnostics) = Resolve(
            """
            import "lib.trm"

            input a
            sum = Adder(a, a)
            """,
            new Dictionary<string, string>
            {
                ["/tmp/lib.trm"] = "pub macro Adder(x, y) { x }"
            }
        );

        Assert.Empty(diagnostics.Items);
        var symbol = Assert.IsType<MacroSymbol>(CalleeSymbolOf(module));
        Assert.Equal("/tmp/lib.trm", symbol.Owner.SourceSection.SourceFile.Path.Path);
    }

    [Fact]
    public void Lookup_UnknownName_IsStillUnresolved()
    {
        var (module, diagnostics) = Resolve("""
                                            input a
                                            x = NoSuchMacro(a)
                                            """);

        Assert.IsType<UnresolvedSymbol>(CalleeSymbolOf(module));
        var error = Assert.Single(diagnostics.Errors);
        Assert.Contains("NoSuchMacro", error.Message);
    }
}
