using Compiler.Diagnostics;
using Compiler.Ir;
using Compiler.Source;

namespace Compiler.Lowerings.PartialEvaluation;

public interface IValue;

record BaroInt(long Value) : IValue;
record BaroFloat(double Value) : IValue;
record BaroString(string Value) : IValue;
record BaroBool(bool Value) : IValue;
record BaroNotConnected : IValue;
record BaroStruct(Dictionary<string, IValue> Value) : IValue;
record BaroClosure(BaroMacroDefinition Def, EvaluationEnvironment.Scope? Scope) : IValue;
record BaroBuiltin(BaroBuiltInDefinition Def) : IValue;
abstract record BaroLazy(IBaroExpression Thunk, EvaluationEnvironment.Scope? DefiningScope) : IValue;
sealed record BaroConstLazy(IBaroExpression Thunk, EvaluationEnvironment.Scope? DefiningScope) : BaroLazy(Thunk, DefiningScope);
sealed record BaroVarLazy(IBaroExpression Thunk, EvaluationEnvironment.Scope? DefiningScope) : BaroLazy(Thunk, DefiningScope);
record BaroDynamic(IBaroExpression Residual) : IValue;
record BaroError : IValue
{
    public Diagnostic Cause { get; }
    private BaroError(Diagnostic cause) => Cause = cause;

    internal static BaroError Report(DiagnosticsContainer d, IBaroNode at, string msg) => new(d.Error(at, msg));
    internal static BaroError Report(DiagnosticsContainer d, SourceSection at, string msg) => new(d.Error(at, msg));
    internal static BaroError FromNode(BaroErrorExpression node) => new(node.Cause);
}

static class DiagnosticsExtensions
{
    extension(DiagnosticsContainer d)
    {
        public BaroError ErrorValue(IBaroNode at, string msg)
        {
            return BaroError.Report(d, at, msg);
        }

        public BaroError ErrorValue(SourceSection at, string msg)
        {
            return BaroError.Report(d, at, msg);
        }
    }
}
