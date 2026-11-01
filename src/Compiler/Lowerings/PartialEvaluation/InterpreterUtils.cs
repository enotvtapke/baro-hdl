using Compiler.Ir;
using Compiler.Lowerings.NameResolution;
using Compiler.Source;
using Compiler.Support;

namespace Compiler.Lowerings.PartialEvaluation;

public static class InterpreterUtils
{
    internal static BaroDynamic BuiltInCall(BuiltIn name, SourceSection section, params IBaroExpression[] args) => 
        BuiltInCall(name, section, args, []);

    internal static BaroDynamic BuiltInCall(BuiltIn name, SourceSection section, IBaroExpression[] args, IBaroExpression[] settings) =>
        new BaroDynamic(
            new BaroCall(
                new BaroReference(new BaroIdentifier(name.ToString()) { SourceSection = section })
                    { SourceSection = section, Symbol = BuiltIns.ByName(name)?.Symbol! },
                settings.Select(s => new BaroCallArgument(s) { SourceSection = s.SourceSection}).ToList(),
                args.Select(a => new BaroCallArgument(a) { SourceSection = a.SourceSection }).ToList()
            ) { SourceSection = section }
        );
    
    internal static IBaroExpression LiftToStatic(IValue value, SourceSection at)
    {
        if (value is BaroDynamic)
            throw new BaroCompilationException($"Cannot reify value {value} to static value");
        return Lift(value, at);
    }

    internal static IBaroExpression Lift(IValue value, SourceSection at)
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
            _ => throw new BaroCompilationException($"Cannot lift value {value} to IR node at {at}")
        };
    }
}