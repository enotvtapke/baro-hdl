using Compiler.Diagnostics;
using Compiler.Lowerings.NameResolution;
using Compiler.Pipeline;
using Compiler.Source;

namespace Compiler.UnitTests.Pipeline;

public class PipelineTest
{
    private static readonly string MainPath = Path.Combine(Path.GetTempPath(), "Main.baro");

    private static (Compiler.Pipeline.Pipeline Pipeline, CompilationUnit Program, DiagnosticsContainer Diagnostics) Setup(
        string mainSource,
        Dictionary<string, string>? otherFiles = null
    )
    {
        var files = new Dictionary<string, string>(otherFiles ?? []) { [MainPath] = mainSource };
        var diagnostics = new DiagnosticsContainer();
        var sources = new SourceManager([], new InMemoryFileSystem(files));
        var mainFile = new AbsolutePath(MainPath);
        var entry = new SourceModule(new ModuleLocation(new FolderPackage(mainFile.Parent), mainFile.FileName), mainSource);
        var context = new CompilationContext(diagnostics, sources, new SymbolFactory(), new CompilerLimits());
        return (new Compiler.Pipeline.Pipeline(context), new CompilationUnit(entry), diagnostics);
    }

    [Fact]
    public void PassOrder_MatchesStageEnum()
    {
        var (pipeline, _, _) = Setup("");

        Assert.Equal(Enum.GetValues<Stage>(), pipeline.Passes.Select(p => p.Stage));
    }

    [Fact]
    public void Run_StopsAfterRequestedStage()
    {
        var (pipeline, program, diagnostics) = Setup("import \"/missing.baro\"\ninput a\n{ a }");
        var ran = new List<Stage>();

        var result = pipeline.Run(program, Stage.Parse, (pass, _) => ran.Add(pass.Stage));

        Assert.Equal([Stage.Parse], ran);
        Assert.False(diagnostics.HasErrors);
        Assert.Single(result.Modules);
    }

    [Fact]
    public void Run_StopsAtFirstFailingPass()
    {
        var (pipeline, program, diagnostics) = Setup("import \"/missing.baro\"\ninput a\n{ a }");
        var ran = new List<Stage>();

        pipeline.Run(program, afterPass: (pass, _) => ran.Add(pass.Stage));

        Assert.Equal([Stage.Parse, Stage.ResolveImports], ran);
        Assert.True(diagnostics.HasErrors);
    }

    [Fact]
    public void Run_DefaultRunsEveryStage()
    {
        var (pipeline, program, diagnostics) = Setup("input a\n{ Adder(a, a) }");
        var ran = new List<Stage>();

        pipeline.Run(program, afterPass: (pass, _) => ran.Add(pass.Stage));

        Assert.Equal(Enum.GetValues<Stage>(), ran);
        Assert.False(diagnostics.HasErrors);
    }
}
