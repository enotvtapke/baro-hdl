using Compiler.Diagnostics;
using Compiler.Ir;
using Compiler.Lowerings.NameResolution;
using Compiler.Source;
using Compiler.Support;

namespace Compiler.Lowerings.PartialEvaluation;

public class ResidualBuilder(DiagnosticsContainer diagnostics, SymbolFactory symbols)
{
    private readonly List<BaroDefineVarStatement> _statements = [];
    public IReadOnlyList<BaroDefineVarStatement> Statements => _statements;

    private long _tmpCounter;

    internal BaroReference DefineTmpVar(IBaroExpression value)
    {
        if (value is BaroReference { Name.Name: var to })
            throw new BaroCompilationException($"Attempt to create a variable pointing to another variable {to}");
        var at = value.SourceSection;
        var name = new BaroIdentifier($"tmp{++_tmpCounter}") { SourceSection = at };
        var varDef = symbols.Bind(new BaroDefineVarStatement(name, value) { SourceSection = at });
        _statements.Add(varDef);
        return new BaroReference(varDef.Name) { SourceSection = at, Symbol = varDef.Symbol };
    }
    
    internal BaroReference CreateTmpVar(SourceSection at)
    {
        var name = new BaroIdentifier($"tmp{++_tmpCounter}") { SourceSection = at };
        var varDef = symbols.Bind(new BaroDefineVarStatement(
            name,
            new BaroNotConnectedLiteral { SourceSection = Constants.SyntheticSourceSection }
        ) { SourceSection = Constants.SyntheticSourceSection });
        return new BaroReference(varDef.Name) { SourceSection = at, Symbol = varDef.Symbol };
    }

    internal BaroReference DefineVar(VarSymbol symbol, IBaroExpression value)
    {
        var at = value.SourceSection;
        var name = new BaroIdentifier(symbol.Name) { SourceSection = value.SourceSection };
        var varDef = new BaroDefineVarStatement(name, value) { SourceSection = at, Symbol = symbol };
        symbol.Update(varDef);
        _statements.Add(varDef);
        return new BaroReference(varDef.Name) { SourceSection = at, Symbol = varDef.Symbol };
    }

    internal IBaroExpression MaterializeStatic(IValue value, SourceSection at, string subject = "Value")
    {
        if (value is BaroDynamic) diagnostics.Error(at, $"{subject} must be static, but its value is a signal");
        if (value is BaroNotConnected) diagnostics.Error(at, $"{subject} must have a value, but it is not connected");
        return Materialize(Scalar(value, at, $"{subject} must be a single value"), at);
    }

    internal IBaroExpression MaterializeSignal(IValue value, SourceSection at, string subject) =>
        Materialize(Scalar(value, at, $"{subject} must be a signal"), at);

    private IValue Scalar(IValue value, SourceSection at, string expectation) =>
        value switch
        {
            BaroStruct => diagnostics.ErrorValue(at, $"{expectation}, but its value is a struct"),
            BaroClosure or BaroBuiltin => diagnostics.ErrorValue(at, $"{expectation}, but its value is a macro"),
            _ => value
        };

    internal IBaroExpression Materialize(IValue value, SourceSection at) =>
        value switch
        {
            BaroDynamic { Residual: BaroNode residual } => (IBaroExpression)(residual with { SourceSection = at }),
            BaroFloat baroFloat => new BaroFloatLiteral(baroFloat.Value) { SourceSection = at },
            BaroInt baroInt => new BaroIntLiteral(baroInt.Value) { SourceSection = at },
            BaroString baroString => new BaroStringLiteral(baroString.Value) { SourceSection = at },
            BaroBool baroBool => new BaroBoolLiteral(baroBool.Value) { SourceSection = at },
            BaroStruct baroStruct => new BaroStructLiteral(baroStruct.Value.Select(f =>
                new BaroStructLiteral.BaroStructLiteralField(
                    new BaroIdentifier(f.Key) { SourceSection = at }, Materialize(f.Value, at)
                )).ToList()) { SourceSection = at },
            BaroNotConnected => new BaroNotConnectedLiteral { SourceSection = at },
            BaroError baroError => new BaroErrorExpression(baroError.Cause) { SourceSection = at },
            _ => Materialize(diagnostics.ErrorValue(at, "A macro cannot be used as a signal or as a static value"), at)
        };
}