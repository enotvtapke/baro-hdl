using System.Globalization;
using Compiler.Ir;
using Compiler.Support;

namespace Compiler.Netlist;

public class IrToNetlistTranslator
{
    private readonly List<Component> _components = [];
    private readonly List<Wire> _wires = [];
    private readonly Dictionary<long, Instance> _vars = [];

    public Netlist Translate(BaroModule module)
    {
        foreach (var statement in module.Main.Body.Statements) Translate(statement);
        if (module.Main.Body.Expression is not BaroStructLiteral structLiteral) 
            throw new BaroCompilationException($"Only struct can be result of the module, got {module.Main.Body.Expression}");
        return new Netlist(
            Components: _components,
            Wires: _wires,
            Inputs: module.Main.Parameters.Select(p => new InputPort(p.Name.Name)).ToList(),
            Outputs: structLiteral.Fields.Select(f => new OutputPort(f.Name.Name)).ToList()
        );
    }

    private sealed record Instance(Component Component, BaroBuiltInDefinition Definition)
    {
        // TODO Add diagnostics lowering to make it user error before hard exception is thrown on this stage
        public Pin SoleOutput() => Definition.Outputs is [var only]
            ? new Pin(only.Name, Component)
            : throw new BaroCompilationException(
                $"{Definition.Kind} has {Definition.Outputs.Count} outputs, one must be selected");
    }

    private void Translate(IBaroStatement statement)
    {
        switch (statement)
        {
            case BaroDefineVarStatement { Symbol: { } symbol, Value: BaroCall call }:
                _vars.Add(symbol.Id, Instantiate(call));
                break;
            case BaroExprStatement { Expr: BaroCall call }:
                Instantiate(call);
                break;
            default:
                throw new BaroCompilationException($"Cannot translate statement {statement.SourceSection} to netlist");
        }
    }

    private Instance Instantiate(BaroCall call)
    {
        if (call.Callee is not BaroReference { Symbol: BuiltInSymbol { Owner: var definition } })
            throw new BaroCompilationException($"Call to non-builtin {call.Callee} in netlist translator");

        var component = new Component(
            definition.Kind,
            definition.Settings.Zip(call.Settings).ToDictionary(
                s => s.First.Name.Name,
                s => LiteralToString(s.Second.Expression)
            )
        );
        _components.Add(component);

        foreach (var (parameter, argument) in definition.Parameters.Zip(call.Arguments))
            Connect(argument.Expression, new Pin(parameter.Name.Name, component));

        return new Instance(component, definition);
    }

    private void Connect(IBaroExpression source, Pin to)
    {
        switch (source)
        {
            case BaroNotConnectedLiteral:
                break;
            case BaroWireMerge merge:
                foreach (var wire in merge.Wires) Connect(wire, to);
                break;
            default:
                _wires.Add(new Wire(OutputPin(source), to));
                break;
        }
    }

    private Pin OutputPin(IBaroExpression source) => source switch
    {
        BaroMemberAccess { Target: var target, MemberName.Name: var pin } => new Pin(pin, Resolve(target).Component),
        _ => Resolve(source).SoleOutput()
    };

    private Instance Resolve(IBaroExpression source) => source switch
    {
        BaroReference { Symbol: { } symbol } => _vars[symbol.Id],
        BaroCall call => Instantiate(call),
        _ => throw new BaroCompilationException($"Unexpected signal source {source} in netlist translator")
    };

    private static string LiteralToString(IBaroExpression literal) => literal switch
    {
        BaroFloatLiteral f => f.Value.ToString(CultureInfo.InvariantCulture),
        BaroIntLiteral i => i.Value.ToString(CultureInfo.InvariantCulture),
        BaroStringLiteral s => s.Value,
        _ => throw new BaroCompilationException($"Setting value {literal} is not a static literal")
    };
}
