namespace Compiler.Ir;

public abstract record Symbol
{
    public required long Id { get; init; }
    public required string Name { get; init; }
}

public record VarSymbol(BaroDefineVarStatement Declaration) : Symbol;

public record MacroSymbol(BaroMacroDefinition Declaration) : Symbol;

public record ParamSymbol(BaroParameter Declaration) : Symbol;

public record ConstSymbol(BaroConstDefinition Declaration) : Symbol;

public record InputSymbol(BaroInputDeclaration Declaration) : Symbol;

// TODO maybe I should add symbols to every declaration and have separate class for declarations.