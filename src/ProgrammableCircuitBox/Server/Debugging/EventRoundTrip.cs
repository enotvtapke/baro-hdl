using Barotrauma;
using Barotrauma.Networking;
using ProgrammableCircuitBox.Circuits;

namespace ProgrammableCircuitBox;

public sealed partial class Plugin
{
    partial void RegisterPlatformDebugCommands() =>
        Register("pcb_events", "pcb_events: serialize the circuit events of the box and read them back",
            OnBox((box, _) => GameConsole.NewMessage(box.DescribeEvents())));
}

public sealed partial class BaroCompiler
{
    public string DescribeEvents()
    {
        var ports = RoundTrip(_assembly!.Ports);
        var parts = CircuitParts.Select(RoundTrip).ToList();
        var intact = ports.Read.Inputs.Labels.SequenceEqual(ports.Sent.Inputs.Labels)
                     && ports.Read.Outputs.Labels.SequenceEqual(ports.Sent.Outputs.Labels)
                     && ports.Read.Inputs.Position == ports.Sent.Inputs.Position
                     && parts.All(part => part.Read.Components.SequenceEqual(part.Sent.Components)
                                          && part.Read.Wires.SequenceEqual(part.Sent.Wires));
        var components = parts.Sum(part => part.Read.Components.Length);
        var wires = parts.Sum(part => part.Read.Wires.Length);
        return $"Reset event: {ports.Bytes} bytes; {parts.Count} part events, " +
               $"largest {parts.Max(part => part.Bytes)} bytes; " +
               $"{components} components and {wires} wires read back {(intact ? "intact" : "CHANGED")}";
    }

    private static (T Sent, T Read, int Bytes) RoundTrip<T>(T payload) where T : INetSerializableStruct
    {
        var message = new ReadWriteMessage();
        payload.Write(message);
        var bytes = message.LengthBytes;
        message.BitPosition = 0;
        return (payload, INetSerializableStruct.Read<T>(message), bytes);
    }
}
