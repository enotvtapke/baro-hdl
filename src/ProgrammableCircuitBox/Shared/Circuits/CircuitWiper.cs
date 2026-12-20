using Barotrauma;
using Barotrauma.Items.Components;

namespace ProgrammableCircuitBox.Circuits;

public static class CircuitWiper
{
    public static void Wipe(CircuitBox box)
    {
        box.Components.ForEach(component => component.Remove());
        box.Wires.ForEach(wire => wire.Remove());
        box.Components.Clear();
        box.Wires.Clear();
        box.Labels.Clear();
        foreach (var port in box.Inputs.Concat<CircuitBoxConnection>(box.Outputs)) Disconnect(port);
        foreach (var node in box.InputOutputNodes) ClearLabels(node);
        box.OnViewUpdateProjSpecific();
    }

    private static void Disconnect(CircuitBoxConnection port)
    {
        port.ExternallyConnectedFrom.Clear();
        port.Connection.CircuitBoxConnections.Clear();
        (port as CircuitBoxInputConnection)?.ExternallyConnectedTo.Clear();
    }

    private static void ClearLabels(CircuitBoxInputOutputNode node) =>
        node.ReplaceAllConnectionLabelOverrides(node.ConnectionLabelOverrides.Keys.ToDictionary(pin => pin, _ => ""));
}
