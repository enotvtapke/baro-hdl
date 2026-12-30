using Compiler.Pipeline.Passes;
using Compiler.Support;

namespace Compiler.Pipeline;

public sealed class Pipeline
{
    private readonly CompilationContext _context;

    public Pipeline(CompilationContext context)
    {
        _context = context;
        Passes =
        [
            new ParsePass(context.Diagnostics),
            new ResolveImportsPass(context.Diagnostics, context.Sources, context.Symbols),
            new ResolveVariablesPass(context.Diagnostics, context.Symbols),
            new PartialEvaluationPass(context.Diagnostics, context.Symbols, context.Limits),
            new MergeAliasesPass(context.Diagnostics),
            new ReifyBinOpsPass(),
            new ReifyLiteralsPass(context.Symbols),
            new CheckOutputSelectionPass(context.Diagnostics)
        ];

        if (!Passes.Select(p => p.Stage).SequenceEqual(Enum.GetValues<Stage>()))
            throw new BaroCompilationException(
                $"Pipeline passes do not match the {nameof(Stage)} enum: " +
                $"[{string.Join(", ", Passes.Select(p => p.Stage))}] vs [{string.Join(", ", Enum.GetValues<Stage>())}]");
    }

    public IReadOnlyList<IPass> Passes { get; }

    public CompilationUnit Run(CompilationUnit program, Stage? stopAfter = null, Action<IPass, CompilationUnit>? afterPass = null)
    {
        foreach (var pass in Passes)
        {
            program = pass.Run(program);
            afterPass?.Invoke(pass, program);
            if (_context.Diagnostics.HasErrors || pass.Stage == stopAfter) break;
        }

        return program;
    }
}
