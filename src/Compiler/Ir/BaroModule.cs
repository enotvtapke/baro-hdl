using Compiler.Source;

namespace Compiler.Ir;

public record BaroModule(
    List<BaroImport> Imports,
    List<IBaroGlobalDefinition> Definitions,
    List<BaroInputDeclaration> InputDeclarations,
    List<BaroDefineVarStatement> DefineVarStatements
) : BaroNode;

public record BaroImport(string Path, BaroIdentifier? Alias = null, AbsolutePath? ResolvedPath = null) : BaroNode;