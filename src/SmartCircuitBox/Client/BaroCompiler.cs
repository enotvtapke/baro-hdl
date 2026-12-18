using Barotrauma;
using Barotrauma.Networking;
using SmartCircuitBox.Circuits;
using SmartCircuitBox.Networking;

namespace SmartCircuitBox;

public sealed partial class BaroCompiler
{
    public void Apply(CompilerState state)
    {
        Source = state.Source;
        Output = state.Output;
    }

    public void ClientEventRead(IReadMessage msg, float sendingTime)
    {
        switch ((CircuitEventKind)msg.ReadByte())
        {
            case CircuitEventKind.Reset:
                CircuitWiper.Wipe(Box);
                INetSerializableStruct.Read<PortLayout>(msg).ApplyTo(Box);
                break;
            case CircuitEventKind.Parts:
                Add(INetSerializableStruct.Read<CircuitParts>(msg));
                break;
        }
    }

    private void Add(CircuitParts parts)
    {
        foreach (var component in parts.Components) Box.AddComponentFromData(component);
        foreach (var wire in parts.Wires) Box.AddWireFromData(wire);
    }
}
