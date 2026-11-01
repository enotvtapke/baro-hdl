namespace Compiler.Pipeline;

public enum Stage
{
    Parse,
    ResolveImports,
    ResolveVariables,
    CheckNoRecursion,
    PartialEvaluation
}
