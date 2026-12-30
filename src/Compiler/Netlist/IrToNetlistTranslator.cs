using System.Globalization;
using Compiler.Ir;
using Compiler.Support;

namespace Compiler.Netlist;

public class IrToNetlistTranslator
{
    private const string ImplicitOutput = "out";

    private readonly List<Component> _components = [];
    private readonly List<Wire> _wires = [];
    private readonly Dictionary<long, InputPort> _inputs = [];
    private readonly Dictionary<long, Component> _variables = [];

    public Netlist Translate(BaroModule module)
    {
        var main = module.Main;
        foreach (var input in main.Parameters)
            _inputs.Add(input.Symbol!.Id, new InputPort(input.Name.Name, input.SourceSection));
        var instances = main.Body.Statements.Select(Translate).ToList();
        foreach (var (component, call) in instances) ConnectInputs(component, call);
        var outputs = Outputs(main.Body.Expression).Select(output => Expose(output.Name, output.Signal)).ToList();
        return new Netlist(_components, _wires, _inputs.Values.ToList(), outputs);
    }

    private static IEnumerable<(string Name, IBaroExpression Signal)> Outputs(IBaroExpression result, string? name = null) =>
        result is BaroStructLiteral { Fields: var fields }
            ? fields.SelectMany(field => Outputs(field.Value, name is null ? field.Name.Name : $"{name}.{field.Name.Name}"))
            : [(name ?? ImplicitOutput, result)];

    private OutputPort Expose(string name, IBaroExpression signal)
    {
        var output = new OutputPort(name, signal.SourceSection);
        Connect(signal, output);
        return output;
    }

    private (Component Component, BaroCall Call) Translate(IBaroStatement statement)
    {
        switch (statement)
        {
            case BaroDefineVarStatement { Symbol: { } symbol, Value: BaroCall call }:
                var component = Instantiate(call);
                _variables.Add(symbol.Id, component);
                return (component, call);
            case BaroExprStatement { Expr: BaroCall call }:
                return (Instantiate(call), call);
            default:
                throw new BaroCompilationException($"Cannot translate statement {statement.SourceSection} to netlist");
        }
    }

    private Component Instantiate(BaroCall call)
    {
        var definition = Definition(call);
        var component = new Component(
            definition.Kind,
            definition.Settings.Zip(call.Settings, (setting, value) =>
                new Setting(setting.Name.Name, LiteralToString(value.Expression))
            ).ToList(),
            definition.Parameters.Select(parameter => parameter.Name.Name).ToList(),
            definition.Outputs.Select(output => output.Name).ToList(),
            call.SourceSection
        );
        _components.Add(component);
        return component;
    }

    private void ConnectInputs(Component component, BaroCall call)
    {
        foreach (var (parameter, argument) in Definition(call).Parameters.Zip(call.Arguments))
            Connect(argument.Expression, new Pin(parameter.Name.Name, component));
    }

    private static BaroBuiltInDefinition Definition(BaroCall call) =>
        call.Callee is BaroReference { Symbol: BuiltInSymbol { Owner: var definition } }
            ? definition
            : throw new BaroCompilationException($"Call to non-builtin {call.Callee} in netlist translator");

    private void Connect(IBaroExpression signal, Endpoint to)
    {
        switch (signal)
        {
            case BaroNotConnectedLiteral:
                break;
            case BaroWireMerge merge:
                foreach (var wire in merge.Wires) Connect(wire, to);
                break;
            default:
                _wires.Add(new Wire(Source(signal), to));
                break;
        }
    }

    private Endpoint Source(IBaroExpression signal) =>
        signal switch
        {
            BaroReference { Symbol: ParamSymbol input } => _inputs[input.Id],
            BaroMemberAccess { Target: var target, MemberName.Name: var output } => new Pin(output, Driver(target)),
            _ => SoleOutput(Driver(signal))
        };

    private Component Driver(IBaroExpression signal) =>
        signal is BaroReference { Symbol: { } variable }
            ? _variables[variable.Id]
            : throw new BaroCompilationException($"Unexpected signal source {signal} in netlist translator");

    private static Pin SoleOutput(Component component) =>
        component.Outputs is [var only]
            ? new Pin(only, component)
            : throw new BaroCompilationException(
                $"{component.Kind} has {component.Outputs.Count} outputs, one must be selected");

    private static string LiteralToString(IBaroExpression literal) =>
        literal switch
        {
            BaroFloatLiteral f => f.Value.ToString(CultureInfo.InvariantCulture),
            BaroIntLiteral i => i.Value.ToString(CultureInfo.InvariantCulture),
            BaroStringLiteral s => s.Value,
            BaroBoolLiteral b => b.Value ? "True" : "False",
            _ => throw new BaroCompilationException($"Setting value {literal} is not a static literal")
        };
}
