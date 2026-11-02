using Compiler.Diagnostics;
using Compiler.Ir;
using Compiler.Source;

namespace Compiler.Lowerings.PartialEvaluation;

public class LiftHelper(DiagnosticsContainer diagnostics)
{
    internal IBaroExpression LiftToStatic(IValue value, SourceSection at)
    {
        if (value is BaroDynamic) diagnostics.Error(at, $"Dynamic value {value} in static context");
        return Lift(value, at);
    }

    internal IBaroExpression Lift(IValue value, SourceSection at)
    {
        return value switch
        {
            BaroDynamic baroDynamic => baroDynamic.Residual,
            BaroFloat baroFloat => new BaroFloatLiteral(baroFloat.Value) { SourceSection = at },
            BaroInt baroInt => new BaroIntLiteral(baroInt.Value) { SourceSection = at },
            BaroString baroString => new BaroStringLiteral(baroString.Value) { SourceSection = at },
            BaroStruct baroStruct => new BaroStructLiteral(baroStruct.Value.Select(f =>
                new BaroStructLiteral.BaroStructLiteralField(
                    new BaroIdentifier(f.Key) { SourceSection = at }, Lift(f.Value, at)
                )).ToList()) { SourceSection = at },
            BaroNotConnected => new BaroNotConnectedLiteral { SourceSection = at },
            BaroError baroError => new BaroErrorExpression(baroError.Cause) { SourceSection = at },
            _ => Error()
        };

        IBaroExpression Error()
        {
            diagnostics.Error(at, $"Cannot materialize value {value} to language construct");
            return new BaroNotConnectedLiteral { SourceSection = at};
        }
    }
}