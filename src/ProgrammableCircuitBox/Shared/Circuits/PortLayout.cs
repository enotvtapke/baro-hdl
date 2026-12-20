using System.Collections.Immutable;
using Barotrauma;
using Barotrauma.Items.Components;
using Microsoft.Xna.Framework;
using NodeType = Barotrauma.CircuitBoxInputOutputNode.Type;

namespace ProgrammableCircuitBox.Circuits;

[NetworkSerialize]
public readonly record struct PinLabel(string Pin, string Label) : INetSerializableStruct;

[NetworkSerialize]
public readonly record struct PortNode(Vector2 Position, ImmutableArray<PinLabel> Labels) : INetSerializableStruct
{
    public void ApplyTo(CircuitBoxInputOutputNode node)
    {
        node.Position = Position;
        node.ReplaceAllConnectionLabelOverrides(Labels.ToDictionary(label => label.Pin, label => label.Label));
    }
}

[NetworkSerialize]
public readonly record struct PortLayout(PortNode Inputs, PortNode Outputs) : INetSerializableStruct
{
    public void ApplyTo(CircuitBox box)
    {
        Inputs.ApplyTo(Node(box, NodeType.Input));
        Outputs.ApplyTo(Node(box, NodeType.Output));
    }

    private static CircuitBoxInputOutputNode Node(CircuitBox box, NodeType type) =>
        box.InputOutputNodes.First(node => node.NodeType == type);
}
