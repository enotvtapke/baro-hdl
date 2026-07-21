namespace Compiler.Ir;

public record BaroModule(
    List<BaroImport> Imports,
    List<IBaroDefinition> Definitions,
    List<BaroInputDeclaration> InputDeclarations,
    List<BaroDefineVarStatement> DefineVarStatements
) : BaroNode;

public record BaroImport(string Path, string? Alias = null) : BaroNode;