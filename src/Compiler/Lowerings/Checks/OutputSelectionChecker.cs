using Compiler.Diagnostics;
using Compiler.Ir;

namespace Compiler.Lowerings.Checks;

// TODO This checker should be deleted when static types will be supported
public class OutputSelectionChecker(DiagnosticsContainer diagnostics)
{
    private readonly Dictionary<long, BaroBuiltInDefinition> _components = [];

    public void Check(BaroMacroDefinition main)
    {
        var calls = new List<BaroCall>();
        foreach (var statement in main.Body.Statements)
        {
            switch (statement)
            {
                case BaroDefineVarStatement { Symbol: { } symbol, Value: BaroCall call }:
                    calls.Add(call);
                    if (BuiltInOf(call) is { } definition) _components[symbol.Id] = definition;
                    break;
                case BaroExprStatement { Expr: BaroCall call }:
                    calls.Add(call);
                    break;
            }
        }

        foreach (var call in calls) CheckArguments(call);
        CheckResult(main.Body.Expression);
    }
    
    private void CheckResult(IBaroExpression result, string? circuitOutput = null)
    {
        if (result is BaroStructLiteral structLiteral)
            foreach (var field in structLiteral.Fields)
                CheckResult(field.Value, circuitOutput is null ? field.Name.Name : $"{circuitOutput}.{field.Name.Name}");
        else
            CheckWire(result, circuitOutput);
    }

    private void CheckArguments(BaroCall call)
    {
        foreach (var argument in call.Arguments) CheckWire(argument.Expression);
    }

    private void CheckWire(IBaroExpression wire, string? atFieldName = null)
    {
        switch (wire)
        {
            case BaroWireMerge merge:
                foreach (var merged in merge.Wires) CheckWire(merged, atFieldName);
                break;
            case BaroMemberAccess { Target: BaroWireMerge, MemberName: var output }:
                diagnostics.Error(output, $"Merged signals have no output {output} to select");
                break;
            case BaroMemberAccess { Target: var target, MemberName: var output }:
                if (ComponentOf(target) is not { } selected)
                    diagnostics.Error(output, $"Output {output} is selected from a signal, but only a component has outputs");
                else if (selected.Outputs.All(o => o.Name != output.Name))
                    diagnostics.Error(
                        output, $"Component {selected.Name} has no output {output}. Existing outputs: {Outputs(selected)}"
                    );
                break;
            default:
                if (ComponentOf(wire) is { Outputs.Count: not 1 } component)
                    diagnostics.Error(wire, OutputNotSelected(component, atFieldName));
                break;
        }
    }

    private BaroBuiltInDefinition? ComponentOf(IBaroExpression source) =>
        source is BaroReference { Symbol: { } symbol } ? _components.GetValueOrDefault(symbol.Id) : null;

    private static string OutputNotSelected(BaroBuiltInDefinition component, string? atFieldName)
    {
        var fieldLocation = atFieldName is null ? "" : $"at field '{atFieldName}' ";
        var problem = component.Outputs.Count == 0
            ? $"Component {component.Name} {fieldLocation}has no outputs and cannot be used as a signal"
            : $"Component {component.Name} {fieldLocation}has {component.Outputs.Count} outputs, " +
              $"one of them must be selected: {Outputs(component)}";
        return problem;
    }

    private static BaroBuiltInDefinition? BuiltInOf(BaroCall call) =>
        call.Callee is BaroReference { Symbol: BuiltInSymbol { Owner: var definition } } ? definition : null;

    private static string Outputs(BaroBuiltInDefinition definition) => string.Join(", ", definition.Outputs);
}
