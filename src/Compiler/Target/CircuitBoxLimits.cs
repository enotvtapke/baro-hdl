using Compiler.Diagnostics;
using Compiler.Netlist;
using Compiler.Source;

namespace Compiler.Target;

public sealed record CircuitBoxCapacity(int Components, int Wires, int Inputs, int Outputs)
{
    public static CircuitBoxCapacity Vanilla { get; } = new(64, 10 * CircuitBoxLimits.WiresPerSlot, 10, 10);
}

public sealed class CircuitBoxLimits(DiagnosticsContainer diagnostics, CircuitBoxCapacity capacity)
{
    public const int WiresPerSlot = 32;

    private const int WiresPerPin = 5;
    private const int LabelLength = 32;

    public void Check(Netlist.Netlist netlist)
    {
        var wires = netlist.InternalWires.ToList();
        CheckCount(netlist.Inputs, capacity.Inputs, input => input.Origin, "inputs",
            $"has only {capacity.Inputs} input pins");
        CheckCount(netlist.Outputs, capacity.Outputs, output => output.Origin, "outputs",
            $"has only {capacity.Outputs} output pins");
        CheckCount(netlist.Components, capacity.Components, component => component.Origin, "components",
            $"holds at most {capacity.Components}");
        CheckCount(wires, capacity.Wires, wire => wire.From.Owner.Origin, "wires between components",
            $"holds at most {capacity.Wires}");
        CheckWiresPerPin(wires);
        CheckLabels(netlist.Inputs, "input", input => input.Origin);
        CheckLabels(netlist.Outputs, "output", output => output.Origin);
    }

    private void CheckCount<T>(IReadOnlyList<T> items, int limit, Func<T, SourceSection> origin, string kind, string capacity)
    {
        if (items.Count > limit)
            diagnostics.Error(origin(items[limit]), $"Circuit has {items.Count} {kind}, but a circuit box {capacity}");
    }

    private void CheckWiresPerPin(IEnumerable<(Pin From, Pin To)> wires)
    {
        var overloaded = wires.SelectMany(wire => new[] { wire.From, wire.To })
            .GroupBy(pin => pin)
            .Where(pinWires => pinWires.Count() > WiresPerPin);
        foreach (var pinWires in overloaded)
        {
            var pin = pinWires.Key;
            diagnostics.Error(pin.Owner.Origin,
                $"Pin '{pin.Name}' of {pin.Owner.Kind} is wired to {pinWires.Count()} component pins, " +
                $"but a pin holds at most {WiresPerPin} wires");
        }
    }

    private void CheckLabels<T>(IEnumerable<T> ports, string kind, Func<T, SourceSection> origin) where T : Endpoint
    {
        foreach (var port in ports.Where(port => port.Name.Length > LabelLength))
            diagnostics.Error(origin(port),
                $"Name of {kind} '{port.Name}' is longer than the {LabelLength} characters of a circuit box pin label");
    }
}
