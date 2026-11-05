using Compiler.Diagnostics;
using Compiler.Ir;
using Compiler.Lowerings.NameResolution;
using Compiler.Source;
using Compiler.Support;

namespace Compiler.Lowerings.PartialEvaluation;

public class LiftHelper(DiagnosticsContainer diagnostics, SymbolFactory symbols)
{
    private readonly List<BaroDefineVarStatement> _program = [];
    public IReadOnlyList<BaroDefineVarStatement> Program => _program;

    private readonly Dictionary<string, long> _varNameCounters = [];
    
    internal BaroReference Var(string? name, BaroDynamic d)
    {
        var uniqueName = name ?? "tmp";
        if (!_varNameCounters.TryGetValue(uniqueName, out var count))
        {
            _varNameCounters[uniqueName] = 1;
        }
        else
        {
            _varNameCounters[uniqueName] += 1;
            uniqueName += count;
        }
        if (d is { Residual: BaroReference { Name.Name: var to } })
            throw new BaroCompilationException($"Attempt to create variable {uniqueName} pointing to another variable {to}");
        var value = d.Residual;
        var at = value.SourceSection;
        var varDef = symbols.Bind(new BaroDefineVarStatement(new BaroIdentifier(uniqueName) { SourceSection = at }, value) { SourceSection = at });
        _program.Add(varDef);
        return new BaroReference(varDef.Name with {}) { SourceSection = at, Symbol = varDef.Symbol };
    }
    
    internal IBaroExpression LiftToStatic(IValue value, SourceSection at, string subject = "Value")
    {
        if (value is BaroDynamic) diagnostics.Error(at, $"{subject} must be static, but its value is a signal");
        return Lift(value, at);
    }

    internal IBaroExpression Lift(IValue value, SourceSection at) =>
        value switch
        {
            BaroDynamic { Residual: BaroReference } baroDynamic => baroDynamic.Residual,
            BaroDynamic baroDynamic => Var(null, baroDynamic),
            BaroFloat baroFloat => new BaroFloatLiteral(baroFloat.Value) { SourceSection = at },
            BaroInt baroInt => new BaroIntLiteral(baroInt.Value) { SourceSection = at },
            BaroString baroString => new BaroStringLiteral(baroString.Value) { SourceSection = at },
            BaroStruct baroStruct => new BaroStructLiteral(baroStruct.Value.Select(f =>
                new BaroStructLiteral.BaroStructLiteralField(
                    new BaroIdentifier(f.Key) { SourceSection = at }, Lift(f.Value, at)
                )).ToList()) { SourceSection = at },
            BaroNotConnected => new BaroNotConnectedLiteral { SourceSection = at },
            BaroError baroError => new BaroErrorExpression(baroError.Cause) { SourceSection = at },
            _ => Lift(diagnostics.ErrorValue(at, $"Cannot materialize value {value} to language construct"), at)
        };
}