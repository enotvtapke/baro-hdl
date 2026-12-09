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
        foreach (var statement in main.Body.Statements) Translate(statement);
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

    private void Translate(IBaroStatement statement)
    {
        switch (statement)
        {
            case BaroDefineVarStatement { Symbol: { } symbol, Value: BaroCall call }:
                _variables.Add(symbol.Id, Instantiate(call));
                break;
            case BaroExprStatement { Expr: BaroCall call }:
                Instantiate(call);
                break;
            default:
                throw new BaroCompilationException($"Cannot translate statement {statement.SourceSection} to netlist");
        }
    }

    private Component Instantiate(BaroCall call)
    {
        if (call.Callee is not BaroReference { Symbol: BuiltInSymbol { Owner: var definition } })
            throw new BaroCompilationException($"Call to non-builtin {call.Callee} in netlist translator");

        var component = new Component(
            definition.Kind,
            definition.Settings.Zip(call.Settings, (setting, value) =>
                new Setting(setting.Name.Name, LiteralToString(value.Expression))
            ).ToList(),
            definition.Parameters.Select(parameter => parameter.Name.Name).ToList(),
            definition.Outputs.Select(output => output.Name).ToList(),
            call.SourceSection
        );
        foreach (var (parameter, argument) in definition.Parameters.Zip(call.Arguments))
            Connect(argument.Expression, new Pin(parameter.Name.Name, component));
        _components.Add(component);
        return component;
    }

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
        signal switch
        {
            BaroReference { Symbol: { } symbol } => _variables[symbol.Id],
            BaroCall call => Instantiate(call),
            _ => throw new BaroCompilationException($"Unexpected signal source {signal} in netlist translator")
        };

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
