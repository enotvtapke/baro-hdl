namespace Compiler.Pipeline;

public enum Stage
{
    Parse,
    ResolveImports,
    ResolveVariables,
    PartialEvaluation,
    ReifyBinOps,
    ReifyLiterals,
    CheckOutputSelection
}
