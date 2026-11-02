using Compiler.Diagnostics;
using Compiler.Ir;

namespace Compiler.Lowerings.PartialEvaluation;

public interface IValue;

record BaroInt(long Value) : IValue;
record BaroFloat(double Value) : IValue;
record BaroString(string Value) : IValue;
record BaroNotConnected : IValue;
record BaroStruct(Dictionary<string, IValue> Value) : IValue;
record BaroClosure(BaroMacroDefinition Def, EvaluationEnvironment.Scope? Scope) : IValue;
record BaroBuiltin(BaroBuiltInDefinition Def) : IValue;
record BaroLazy(IBaroExpression Thunk, EvaluationEnvironment.Scope? DefiningScope) : IValue;
record BaroDynamic(IBaroExpression Residual) : IValue;
record BaroError : IValue
{
    public Diagnostic Cause { get; }
    private BaroError(Diagnostic cause) => Cause = cause;

    public static BaroError Report(DiagnosticsContainer d, IBaroNode at, string msg) => new(d.Error(at, msg));

    internal static BaroError FromNode(BaroErrorExpression node) => new(node.Cause);
}
