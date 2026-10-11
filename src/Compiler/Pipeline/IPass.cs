namespace Compiler.Pipeline;

public interface IPass
{
    Stage Stage { get; }

    CompilationUnit Run(CompilationUnit program);
}
