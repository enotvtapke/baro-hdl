namespace Compiler.Pipeline;

public enum Stage
{
    Parse,
    ResolveImports,
    ResolveVariables,
    PartialEvaluation,
    MergeAliases,
    ReifyBinOps,
    ReifyLiterals,
    CheckOutputSelection
}
